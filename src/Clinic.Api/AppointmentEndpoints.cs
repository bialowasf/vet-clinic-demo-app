using System.Data;
using System.Globalization;
using Clinic.Legacy;
using Microsoft.FeatureManagement;

namespace Clinic.Api;

internal static class AppointmentEndpoints
{
    private const string TimestampFormat = "yyyy-MM-ddTHH:mm:ss";

    private static readonly Dictionary<string, int> VisitTypeDurations = new()
    {
        ["Szczepienie"] = 15,
        ["Konsultacja"] = 30,
        ["Zabieg"] = 60
    };

    internal static IResult Vets(ClinicDatabase database)
    {
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection(database.ConnectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Code, Name FROM Vets ORDER BY Code";
        using var reader = command.ExecuteReader();
        var vets = new List<VetResponse>();
        while (reader.Read())
            vets.Add(new VetResponse(reader.GetString(0), reader.GetString(1)));
        return Results.Ok(vets);
    }

    internal static IResult List(ClinicDatabase database, string? date)
    {
        if (!TryDate(date ?? "2027-03-12", out var day))
            return InvalidDate();
        var scheduled = AppointmentBook.ListDay(database.ConnectionString, day).Rows.Cast<DataRow>()
            .Where(row => (string)row["Status"] != Cancelled);
        return Results.Ok(scheduled.Select(ToResponse).ToArray());
    }

    internal static IResult ListV2(ClinicDatabase database, string? date)
    {
        if (!TryDate(date ?? "2027-03-12", out var day))
            return InvalidDate();
        return Results.Ok(AppointmentBook.ListDay(database.ConnectionString, day).Rows.Cast<DataRow>()
            .Select(ToResponseV2).ToArray());
    }

    internal static async Task<IResult> Cancel(ClinicDatabase database, IFeatureManager features, long id, string? asOf)
    {
        if (!await features.IsEnabledAsync(FeatureFlags.VisitCancellation))
            return Results.Problem(title: "Nie znaleziono zasobu.", statusCode: StatusCodes.Status404NotFound);
        var clock = DateTime.Now;
        if (asOf is not null && !TryTimestamp(asOf, out clock))
            return InvalidDate();

        var row = AppointmentBook.Cancel(database.ConnectionString, id, clock).Rows[0];
        var status = (string)row["Status"];
        if (status == "OK")
        {
            var visit = AppointmentBook.ListDay(database.ConnectionString, FindDay(database, id)).Rows.Cast<DataRow>()
                .Single(item => (long)item["Id"] == id);
            return Results.Ok(ToResponseV2(visit));
        }

        return Results.Problem(title: (string)row["Message"], statusCode: status switch
        {
            "NOT_FOUND" => StatusCodes.Status404NotFound,
            "ALREADY_CANCELLED" => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status422UnprocessableEntity
        });
    }

    private static DateTime FindDay(ClinicDatabase database, long id)
    {
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection(database.ConnectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT substr(Start, 1, 10) FROM Appointments WHERE Id = $id";
        command.Parameters.AddWithValue("$id", id);
        return DateTime.ParseExact((string)command.ExecuteScalar()!, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    internal static async Task<IResult> Book(ClinicDatabase database, IFeatureManager features, BookingRequest request,
        string? asOf)
    {
        if (!TryTimestamp(request.Start, out var start))
            return InvalidDate();
        var clock = DateTime.Now;
        if (asOf is not null && !TryTimestamp(asOf, out clock))
            return InvalidDate();

        var duration = request.DurationMinutes;
        if (request.VisitType is not null && await features.IsEnabledAsync(FeatureFlags.VisitTypes))
        {
            if (!VisitTypeDurations.TryGetValue(request.VisitType, out duration))
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["visitType"] = ["Dozwolone rodzaje wizyt: Szczepienie, Konsultacja, Zabieg."]
                });
        }

        var row = AppointmentBook.Book(database.ConnectionString, request.VetCode, request.PetName,
            request.OwnerName, start, duration, clock).Rows[0];
        var status = (string)row["Status"];
        var message = (string)row["Message"];
        if (status == "OK")
        {
            var created = AppointmentBook.ListDay(database.ConnectionString, start.Date).Rows.Cast<DataRow>()
                .Select(ToResponse)
                .Single(item => item.Id == (long)row["Id"]);
            return Results.Created($"/api/appointments/{created.Id}", created);
        }

        return Results.Problem(
            title: message,
            statusCode: status == "CONFLICT" ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest);
    }

    private static IResult InvalidDate() => Results.ValidationProblem(new Dictionary<string, string[]>
    {
        ["date"] = ["Podaj datę w formacie RRRR-MM-DD albo RRRR-MM-DDTHH:mm."]
    });

    private static bool TryDate(string value, out DateTime day) =>
        DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);

    private static bool TryTimestamp(string value, out DateTime timestamp)
    {
        if (DateTime.TryParseExact(value, TimestampFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out timestamp))
            return true;
        if (!DateTime.TryParseExact(value, "yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out timestamp))
            return false;
        return true;
    }

    private static AppointmentResponse ToResponse(DataRow row) => new(
        (long)row["Id"],
        (string)row["VetCode"],
        (string)row["VetName"],
        (string)row["PetName"],
        (string)row["OwnerName"],
        (string)row["Start"],
        (string)row["End"],
        Convert.ToInt32(row["DurationMinutes"]));

    private static AppointmentV2Response ToResponseV2(DataRow row) => new(
        (long)row["Id"],
        (string)row["VetCode"],
        (string)row["VetName"],
        (string)row["PetName"],
        (string)row["OwnerName"],
        (string)row["Start"],
        (string)row["End"],
        Convert.ToInt32(row["DurationMinutes"]),
        (string)row["Status"]);

    private const string Cancelled = "Cancelled";
}

internal sealed record VetResponse(string Code, string Name);
internal sealed record BookingRequest(string VetCode, string PetName, string OwnerName, string Start, int DurationMinutes,
    string? VisitType = null);
internal sealed record AppointmentResponse(long Id, string VetCode, string VetName, string PetName, string OwnerName,
    string Start, string End, int DurationMinutes);
internal sealed record AppointmentV2Response(long Id, string VetCode, string VetName, string PetName, string OwnerName,
    string Start, string End, int DurationMinutes, string Status);
