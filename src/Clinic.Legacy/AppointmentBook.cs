using System;
using System.Data;
using System.Globalization;
using Microsoft.Data.Sqlite;

namespace Clinic.Legacy
{
    public static class AppointmentBook
    {
        public static DataTable ListDay(string connectionString, DateTime day)
        {
            var period = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            using (var connection = new SqliteConnection(connectionString))
            {
                connection.Open();
                var table = DbHelper.GetTable(connection, "Appointments",
                    "SELECT a.Id, a.VetCode, v.Name AS VetName, a.PetName, a.OwnerName, a.Start, a.DurationMinutes, a.Status " +
                    "FROM Appointments a JOIN Vets v ON v.Code = a.VetCode " +
                    "WHERE substr(a.Start, 1, 10) = $day ORDER BY a.Start, a.VetCode",
                    new SqliteParameter("$day", period));
                table.Columns.Add("End", typeof(string));
                foreach (DataRow row in table.Rows)
                {
                    var start = Parse(row["Start"]);
                    row["End"] = start.AddMinutes(Convert.ToInt32(row["DurationMinutes"]))
                        .ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
                }

                return table;
            }
        }

        public static DataTable Book(string connectionString, string vetCode, string petName, string ownerName,
            DateTime start, int durationMinutes)
        {
            return Book(connectionString, vetCode, petName, ownerName, start, durationMinutes, DateTime.Now);
        }

        public static DataTable Book(string connectionString, string vetCode, string petName, string ownerName,
            DateTime start, int durationMinutes, DateTime asOf)
        {
            var result = new DataTable("Booking");
            result.Columns.Add("Status", typeof(string));
            result.Columns.Add("Message", typeof(string));
            result.Columns.Add("Id", typeof(long));
            start = new DateTime(start.Year, start.Month, start.Day, start.Hour, start.Minute, 0);

            #region Rezerwacja
            if (string.IsNullOrWhiteSpace(petName) || string.IsNullOrWhiteSpace(ownerName) || durationMinutes <= 0)
            {
                result.Rows.Add("INVALID", "Podaj zwierzę, opiekuna i dodatni czas wizyty.", 0L);
                return result;
            }

            if (start < asOf)
            {
                result.Rows.Add("PAST", "Nie można rezerwować wizyty w przeszłości.", 0L);
                return result;
            }

            using (var connection = new SqliteConnection(connectionString))
            {
                connection.Open();
                var vet = DbHelper.GetTable(connection, "Vet",
                    "SELECT Code FROM Vets WHERE Code = $code",
                    new SqliteParameter("$code", vetCode));
                if (vet.Rows.Count == 0)
                {
                    result.Rows.Add("UNKNOWN", "Nie ma takiego weterynarza.", 0L);
                    return result;
                }

                var end = start.AddMinutes(durationMinutes);
                var sameDay = DbHelper.GetTable(connection, "Clash",
                    "SELECT Start, DurationMinutes FROM Appointments " +
                    "WHERE VetCode = $vet AND substr(Start, 1, 10) = $day AND Status <> 'Cancelled'",
                    new SqliteParameter("$vet", vetCode),
                    new SqliteParameter("$day", start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
                foreach (DataRow other in sameDay.Rows)
                {
                    var otherStart = Parse(other["Start"]);
                    var otherEnd = otherStart.AddMinutes(Convert.ToInt32(other["DurationMinutes"]));
                    if (start < otherEnd && otherStart < end)
                    {
                        result.Rows.Add("CONFLICT", "Lekarz ma w tym czasie inną wizytę.", 0L);
                        return result;
                    }
                }

                using (var insert = connection.CreateCommand())
                {
                    insert.CommandText =
                        "INSERT INTO Appointments (VetCode, PetName, OwnerName, Start, DurationMinutes) " +
                        "VALUES ($vet, $pet, $owner, $start, $minutes)";
                    insert.Parameters.AddWithValue("$vet", vetCode);
                    insert.Parameters.AddWithValue("$pet", petName.Trim());
                    insert.Parameters.AddWithValue("$owner", ownerName.Trim());
                    insert.Parameters.AddWithValue("$start", Format(start));
                    insert.Parameters.AddWithValue("$minutes", durationMinutes);
                    insert.ExecuteNonQuery();
                    using (var id = connection.CreateCommand())
                    {
                        id.CommandText = "SELECT last_insert_rowid()";
                        result.Rows.Add("OK", "Zarezerwowano wizytę.", (long)id.ExecuteScalar());
                    }
                }
            }
            #endregion

            return result;
        }

        public static DataTable Cancel(string connectionString, long id, DateTime asOf)
        {
            var result = new DataTable("Cancellation");
            result.Columns.Add("Status", typeof(string));
            result.Columns.Add("Message", typeof(string));

            using (var connection = new SqliteConnection(connectionString))
            {
                connection.Open();
                var visit = DbHelper.GetTable(connection, "Visit",
                    "SELECT Start, Status FROM Appointments WHERE Id = $id",
                    new SqliteParameter("$id", id));
                if (visit.Rows.Count == 0)
                {
                    result.Rows.Add("NOT_FOUND", "Nie ma takiej wizyty.");
                    return result;
                }

                if ((string)visit.Rows[0]["Status"] == "Cancelled")
                {
                    result.Rows.Add("ALREADY_CANCELLED", "Wizyta jest już odwołana.");
                    return result;
                }

                if (Parse(visit.Rows[0]["Start"]) - asOf < TimeSpan.FromHours(2))
                {
                    result.Rows.Add("TOO_LATE", "Wizytę można odwołać najpóźniej 2 godziny przed jej początkiem.");
                    return result;
                }

                using (var update = connection.CreateCommand())
                {
                    update.CommandText = "UPDATE Appointments SET Status = 'Cancelled' WHERE Id = $id";
                    update.Parameters.AddWithValue("$id", id);
                    update.ExecuteNonQuery();
                }

                result.Rows.Add("OK", "Odwołano wizytę.");
                return result;
            }
        }

        private static DateTime Parse(object value)
        {
            return DateTime.ParseExact((string)value, "yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
        }

        private static string Format(DateTime value)
        {
            return value.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
        }
    }
}
