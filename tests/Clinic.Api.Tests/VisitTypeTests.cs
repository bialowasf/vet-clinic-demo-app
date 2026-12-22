using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Clinic.Api.Tests;

public class VisitTypeTests
{
    [Theory]
    [InlineData("Szczepienie", "2027-03-12T12:15:00")]
    [InlineData("Konsultacja", "2027-03-12T12:30:00")]
    [InlineData("Zabieg", "2027-03-12T13:00:00")]
    public async Task Duration_comes_from_visit_type(string visitType, string expectedEnd)
    {
        await using var clinic = new ClinicClient();

        var response = await clinic.Book("V01", "2027-03-12T12:00", 999, visitType: visitType);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(expectedEnd, await End(response));
    }

    [Fact]
    public async Task Unknown_visit_type_returns_400()
    {
        await using var clinic = new ClinicClient();

        var response = await clinic.Book("V01", "2027-03-12T12:00", 30, visitType: "Strzyżenie");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Collision_uses_duration_of_visit_type()
    {
        await using var clinic = new ClinicClient();

        var response = await clinic.Book("V01", "2027-03-12T10:30", 15, visitType: "Zabieg");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Without_visit_type_uses_minutes()
    {
        await using var clinic = new ClinicClient();

        var response = await clinic.Book("V01", "2027-03-12T12:00", 20);

        Assert.Equal("2027-03-12T12:20:00", await End(response));
    }

    private static async Task<string?> End(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("end").GetString();
}
