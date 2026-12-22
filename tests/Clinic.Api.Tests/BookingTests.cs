using System.Net;

namespace Clinic.Api.Tests;

public class BookingTests
{
    [Fact]
    public async Task Day_list_contains_seeded_visits()
    {
        await using var clinic = new ClinicClient();

        var response = await clinic.DayList();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await VerifyJson(await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Invalid_date_returns_400()
    {
        await using var clinic = new ClinicClient();

        var response = await clinic.Http.GetAsync("/api/appointments?date=12.03.2027");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Booking_free_slot_returns_created_visit()
    {
        await using var clinic = new ClinicClient();

        var response = await clinic.Book("V02", "2027-03-12T09:00", 20, pet: "Fela", owner: "Adam Kowal");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        await VerifyJson(await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Booking_overlapping_visit_is_rejected_since_reception_ticket()
    {
        await using var clinic = new ClinicClient();

        var response = await clinic.Book("V01", "2027-03-12T10:30", 30);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        await VerifyJson(await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Booking_same_start_is_rejected()
    {
        await using var clinic = new ClinicClient();

        var response = await clinic.Book("V01", "2027-03-12T10:00", 20);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData("2027-03-12T11:30", 20)]
    [InlineData("2027-03-12T08:30", 30)]
    public async Task Booking_touching_visit_is_accepted(string start, int minutes)
    {
        await using var clinic = new ClinicClient();

        var response = await clinic.Book("V01", start, minutes);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Other_vet_can_start_at_the_same_time()
    {
        await using var clinic = new ClinicClient();

        var response = await clinic.Book("V02", "2027-03-12T09:00", 20);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Theory]
    [InlineData("V01", "2027-03-12T07:30", 20, "Figa", "Anna Test")]
    [InlineData("V01", "2027-03-12T12:00", 0, "Figa", "Anna Test")]
    [InlineData("V01", "2027-03-12T12:00", 20, " ", "Anna Test")]
    [InlineData("V01", "2027-03-12T12:00", 20, "Figa", "")]
    [InlineData("V99", "2027-03-12T12:00", 20, "Figa", "Anna Test")]
    [InlineData("V01", "12.03.2027 12:00", 20, "Figa", "Anna Test")]
    public async Task Invalid_booking_returns_400(string vet, string start, int minutes, string pet, string owner)
    {
        await using var clinic = new ClinicClient();

        var response = await clinic.Book(vet, start, minutes, pet, owner);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("PAST", "V01", "2027-03-12T07:30", 20, "Figa")]
    [InlineData("INVALID", "V01", "2027-03-12T12:00", 0, "Figa")]
    [InlineData("UNKNOWN", "V99", "2027-03-12T12:00", 20, "Figa")]
    public async Task Rejection_message_is_stable(string reason, string vet, string start, int minutes, string pet)
    {
        await using var clinic = new ClinicClient();

        var response = await clinic.Book(vet, start, minutes, pet);

        await VerifyJson(await response.Content.ReadAsStringAsync()).UseParameters(reason);
    }

    [Fact]
    public async Task Names_are_trimmed()
    {
        await using var clinic = new ClinicClient();

        var response = await clinic.Book("V02", "2027-03-12T12:00", 15, pet: "  Kropka ", owner: " Ola Lis  ");

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"petName\":\"Kropka\"", body);
        Assert.Contains("\"ownerName\":\"Ola Lis\"", body);
    }

    [Fact]
    public async Task Booked_visit_appears_on_day_list()
    {
        await using var clinic = new ClinicClient();
        await clinic.Book("V02", "2027-03-12T12:00", 15, pet: "Kropka");

        var day = await (await clinic.DayList()).Content.ReadAsStringAsync();

        Assert.Contains("Kropka", day);
    }
}
