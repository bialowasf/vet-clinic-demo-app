namespace Clinic.Api.Tests;

public class OpenApiContractTests
{
    [Fact]
    public async Task Contract_v1_is_unchanged()
    {
        await using var clinic = new ClinicClient();

        var json = await clinic.Http.GetStringAsync("/swagger/v1/swagger.json");

        await VerifyJson(json);
    }

    [Fact]
    public async Task Contract_v2()
    {
        await using var clinic = new ClinicClient();

        var json = await clinic.Http.GetStringAsync("/swagger/v2/swagger.json");

        await VerifyJson(json);
    }
}
