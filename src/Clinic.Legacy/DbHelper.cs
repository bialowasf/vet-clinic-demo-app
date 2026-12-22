using System.Data;
using Microsoft.Data.Sqlite;

namespace Clinic.Legacy
{
    internal static class DbHelper
    {
        internal static DataTable GetTable(SqliteConnection connection, string name, string sql,
            params SqliteParameter[] parameters)
        {
            using (var command = connection.CreateCommand())
            {
                command.CommandText = sql;
                command.Parameters.AddRange(parameters);
                using (var reader = command.ExecuteReader())
                {
                    var table = new DataTable(name);
                    table.Load(reader);
                    return table;
                }
            }
        }
    }
}
