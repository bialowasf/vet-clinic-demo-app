using System.Net.Http.Json;
using System.Text.Json;

namespace Clinic.Api.Tests;

public class ErrorFormatTests
{
    [Fact]
    public async Task Validation_errors_have_lapa_code()
    {
        await using var clinic = new ClinicClient();

        var response = await clinic.Book("V01", "12.03.2027 12:00", 20);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("LAPA-400", body.GetProperty("code").GetString());
    }
}
