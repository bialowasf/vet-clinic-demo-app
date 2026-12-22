namespace Clinic.Api;

internal static class Deprecation
{
    private const string SunsetDate = "Wed, 30 Jun 2027 00:00:00 GMT";

    internal static async ValueTask<object?> V1(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var headers = context.HttpContext.Response.Headers;
        headers["Deprecation"] = "true";
        headers["Sunset"] = SunsetDate;
        return await next(context);
    }
}
