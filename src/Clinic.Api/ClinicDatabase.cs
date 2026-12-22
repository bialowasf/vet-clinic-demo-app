using Microsoft.Data.Sqlite;

namespace Clinic.Api;

public sealed class ClinicDatabase : IDisposable
{
    private readonly SqliteConnection _anchor;

    private ClinicDatabase(SqliteConnection anchor) => _anchor = anchor;

    public string ConnectionString => _anchor.ConnectionString;

    public static ClinicDatabase Create()
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = $"clinic-{Guid.NewGuid():N}",
            Mode = SqliteOpenMode.Memory,
            Cache = SqliteCacheMode.Shared,
            Pooling = false
        }.ToString());

        try
        {
            connection.Open();
            using var seed = typeof(ClinicDatabase).Assembly.GetManifestResourceStream("Clinic.Seed.sql")
                ?? throw new InvalidOperationException("Brak osadzonych danych warsztatowych.");
            using var reader = new StreamReader(seed);
            using var command = connection.CreateCommand();
            command.CommandText = reader.ReadToEnd();
            command.ExecuteNonQuery();
            return new ClinicDatabase(connection);
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    public void Dispose() => _anchor.Dispose();
}
