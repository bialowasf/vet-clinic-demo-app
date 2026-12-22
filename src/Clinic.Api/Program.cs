using Clinic.Api;
using Microsoft.FeatureManagement;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(_ => ClinicDatabase.Create());
builder.Services.AddFeatureManagement();
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    context.ProblemDetails.Extensions["code"] = $"LAPA-{context.ProblemDetails.Status ?? context.HttpContext.Response.StatusCode}");
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Clinic.Api", Version = "1.0" });
    options.SwaggerDoc("v2", new OpenApiInfo { Title = "Clinic.Api", Version = "2.0" });
});

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "v1");
        options.SwaggerEndpoint("/swagger/v2/swagger.json", "v2");
    });
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/api/vets", AppointmentEndpoints.Vets)
    .WithGroupName("v1")
    .WithSummary("Weterynarze")
    .Produces<VetResponse[]>();
app.MapGet("/api/appointments", AppointmentEndpoints.List)
    .WithGroupName("v1")
    .AddEndpointFilter(Deprecation.V1)
    .WithSummary("Wizyty wybranego dnia")
    .WithDescription("date: dzień w formacie RRRR-MM-DD. Domyślnie 2027-03-12.")
    .Produces<AppointmentResponse[]>()
    .ProducesValidationProblem();
app.MapPost("/api/appointments", AppointmentEndpoints.Book)
    .WithGroupName("v1")
    .AddEndpointFilter(Deprecation.V1)
    .WithSummary("Rezerwacja wizyty")
    .WithDescription("Opcjonalny asOf ustala czas, względem którego wizyta jest uznawana za przeszłą. Format: RRRR-MM-DDTHH:mm.")
    .Produces<AppointmentResponse>(StatusCodes.Status201Created)
    .ProducesProblem(StatusCodes.Status400BadRequest)
    .ProducesProblem(StatusCodes.Status409Conflict);

app.MapGet("/api/v2/appointments", AppointmentEndpoints.ListV2)
    .WithGroupName("v2")
    .WithSummary("Wizyty wybranego dnia ze statusem, także odwołane")
    .Produces<AppointmentV2Response[]>()
    .ProducesValidationProblem();
app.MapPost("/api/v2/appointments/{id:long}/cancel", AppointmentEndpoints.Cancel)
    .WithGroupName("v2")
    .WithSummary("Odwołanie wizyty")
    .WithDescription("Najpóźniej 2 godziny przed początkiem wizyty względem asOf. Format asOf: RRRR-MM-DDTHH:mm.")
    .Produces<AppointmentV2Response>()
    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

app.Run();

public partial class Program;
