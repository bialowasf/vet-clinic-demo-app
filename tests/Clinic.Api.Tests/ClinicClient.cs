using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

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

    public static ClinicClient WithFeature(string name, bool enabled) =>
        new(new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { [$"FeatureManagement:{name}"] = enabled.ToString() }))));

    public Task<HttpResponseMessage> Book(string vet, string start, int minutes, string pet = "Figa",
        string owner = "Anna Test", string asOf = AsOf, string? visitType = null) =>
        Http.PostAsJsonAsync($"/api/appointments?asOf={asOf}", new
        {
            vetCode = vet,
            petName = pet,
            ownerName = owner,
            start,
            durationMinutes = minutes,
            visitType
        });

    public Task<HttpResponseMessage> DayList() => Http.GetAsync($"/api/appointments?date={Day}");

    public Task<HttpResponseMessage> Cancel(long id, string asOf = AsOf) =>
        Http.PostAsync($"/api/v2/appointments/{id}/cancel?asOf={asOf}", null);

    public ValueTask DisposeAsync() => _factory.DisposeAsync();
}
