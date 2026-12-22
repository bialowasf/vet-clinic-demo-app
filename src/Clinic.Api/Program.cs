using Clinic.Api;
using Microsoft.FeatureManagement;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(_ => ClinicDatabase.Create());
builder.Services.AddFeatureManagement();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/api/vets", AppointmentEndpoints.Vets)
    .WithSummary("Weterynarze")
    .Produces<VetResponse[]>();
app.MapGet("/api/appointments", AppointmentEndpoints.List)
    .WithSummary("Wizyty wybranego dnia")
    .WithDescription("date: dzień w formacie RRRR-MM-DD. Domyślnie 2027-03-12.")
    .Produces<AppointmentResponse[]>()
    .ProducesValidationProblem();
app.MapPost("/api/appointments", AppointmentEndpoints.Book)
    .WithSummary("Rezerwacja wizyty")
    .WithDescription("Opcjonalny asOf ustala czas, względem którego wizyta jest uznawana za przeszłą. Format: RRRR-MM-DDTHH:mm.")
    .Produces<AppointmentResponse>(StatusCodes.Status201Created)
    .ProducesProblem(StatusCodes.Status400BadRequest)
    .ProducesProblem(StatusCodes.Status409Conflict);

app.Run();

public partial class Program;
