using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Clinic.Api.Tests;

public sealed class ClinicClient : IAsyncDisposable
{
    public const string AsOf = "2027-03-12T08:00";
    public const string Day = "2027-03-12";

    private readonly WebApplicationFactory<Program> _factory;

    public ClinicClient(WebApplicationFactory<Program>? factory = null)
    {
        _factory = factory ?? new WebApplicationFactory<Program>();
        Http = _factory.CreateClient();
    }

    public HttpClient Http { get; }

    public Task<HttpResponseMessage> Book(string vet, string start, int minutes, string pet = "Figa",
        string owner = "Anna Test", string asOf = AsOf) =>
        Http.PostAsJsonAsync($"/api/appointments?asOf={asOf}", new
        {
            vetCode = vet,
            petName = pet,
            ownerName = owner,
            start,
            durationMinutes = minutes
        });

    public Task<HttpResponseMessage> DayList() => Http.GetAsync($"/api/appointments?date={Day}");

    public ValueTask DisposeAsync() => _factory.DisposeAsync();
}
