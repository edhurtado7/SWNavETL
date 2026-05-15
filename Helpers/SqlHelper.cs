using Microsoft.Data.SqlClient;

public static class SqlHelper
{
    public static string BuildConnectionString(SqlConfig sql)
    {
        return $"Server={sql.Server};Database={sql.Database};Integrated Security=True;TrustServerCertificate=True;";
    }

    public static async Task EnsureDatabaseExists(SqlConfig sql)
    {
        var connStr = $"Server={sql.Server};Database=master;Integrated Security=True;TrustServerCertificate=True;";

        using var conn = new SqlConnection(connStr);
        await conn.OpenAsync();

        var cmd = new SqlCommand($@"
IF DB_ID('{sql.Database}') IS NULL
    CREATE DATABASE [{sql.Database}]", conn);

        await cmd.ExecuteNonQueryAsync();
    }

    public static async Task EnsureSchemas(SqlConfig sql)
    {
        using var conn = new SqlConnection(BuildConnectionString(sql));
        await conn.OpenAsync();

        var schemas = new[] { "etl", "raw", "dw" };

        foreach (var s in schemas)
        {
            var cmd = new SqlCommand($@"
IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = '{s}')
    EXEC('CREATE SCHEMA [{s}]')", conn);

            await cmd.ExecuteNonQueryAsync();
        }
    }
}