using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Clinic.Api.Tests;

public class CancellationTests
{
    private const long Mruczek = 2;

    [Fact]
    public async Task Cancel_marks_visit_as_cancelled()
    {
        await using var clinic = ClinicClient.WithFeature(FeatureFlags.VisitCancellation, true);

        var response = await clinic.Cancel(Mruczek);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await VerifyJson(await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Cancelled_visit_stays_on_v2_list_with_status()
    {
        await using var clinic = ClinicClient.WithFeature(FeatureFlags.VisitCancellation, true);
        await clinic.Cancel(Mruczek);

        var response = await clinic.Http.GetAsync($"/api/v2/appointments?date={ClinicClient.Day}");

        await VerifyJson(await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Cancelled_visit_is_hidden_on_v1_list()
    {
        await using var clinic = ClinicClient.WithFeature(FeatureFlags.VisitCancellation, true);
        var before = await (await clinic.DayList()).Content.ReadFromJsonAsync<JsonElement[]>();
        await clinic.Cancel(Mruczek);

        var after = await (await clinic.DayList()).Content.ReadFromJsonAsync<JsonElement[]>();

        Assert.Equal(
            before!.Where(v => v.GetProperty("id").GetInt64() != Mruczek).Select(v => v.GetRawText()),
            after!.Select(v => v.GetRawText()));
    }

    [Fact]
    public async Task Slot_of_cancelled_visit_can_be_booked_again()
    {
        await using var clinic = ClinicClient.WithFeature(FeatureFlags.VisitCancellation, true);
        await clinic.Cancel(Mruczek);

        var response = await clinic.Book("V01", "2027-03-12T10:00", 45);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Theory]
    [InlineData("2027-03-12T08:00", HttpStatusCode.OK)]
    [InlineData("2027-03-12T08:01", HttpStatusCode.UnprocessableEntity)]
    public async Task Cancel_is_allowed_until_two_hours_before_start(string asOf, HttpStatusCode expected)
    {
        await using var clinic = ClinicClient.WithFeature(FeatureFlags.VisitCancellation, true);

        var response = await clinic.Cancel(Mruczek, asOf);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Cancel_errors_have_lapa_codes()
    {
        await using var clinic = ClinicClient.WithFeature(FeatureFlags.VisitCancellation, true);
        await clinic.Cancel(Mruczek);

        var again = await clinic.Cancel(Mruczek);
        var missing = await clinic.Cancel(999);
        var late = await clinic.Cancel(3, "2027-03-12T10:00");

        await Verify(new
        {
            again = await Problem(again),
            missing = await Problem(missing),
            late = await Problem(late)
        });
    }

    [Fact]
    public async Task Cancel_is_not_available_when_flag_is_off()
    {
        await using var clinic = ClinicClient.WithFeature(FeatureFlags.VisitCancellation, false);

        var response = await clinic.Cancel(Mruczek);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var day = await clinic.Http.GetFromJsonAsync<JsonElement[]>($"/api/v2/appointments?date={ClinicClient.Day}");
        Assert.All(day!, v => Assert.Equal("Scheduled", v.GetProperty("status").GetString()));
    }

    [Fact]
    public async Task V1_responses_announce_deprecation()
    {
        await using var clinic = new ClinicClient();

        var list = await clinic.DayList();
        var booking = await clinic.Book("V02", "2027-03-12T12:00", 15);

        foreach (var response in new[] { list, booking })
        {
            Assert.Equal("true", response.Headers.GetValues("Deprecation").Single());
            Assert.Equal("Wed, 30 Jun 2027 00:00:00 GMT", response.Headers.GetValues("Sunset").Single());
        }
    }

    [Fact]
    public async Task V2_responses_are_not_deprecated()
    {
        await using var clinic = new ClinicClient();

        var response = await clinic.Http.GetAsync($"/api/v2/appointments?date={ClinicClient.Day}");

        Assert.False(response.Headers.Contains("Deprecation"));
    }

    private static async Task<object> Problem(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return new
        {
            status = (int)response.StatusCode,
            code = body.GetProperty("code").GetString(),
            title = body.GetProperty("title").GetString()
        };
    }
}
