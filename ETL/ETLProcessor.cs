using System.Text.Json;
using System.Xml.Linq;
using Microsoft.Data.SqlClient;
using System.Linq;

public static class EtlProcessor
{
    public static async Task CreateRawTables(Config config, XDocument metadata)
    {
        using var conn = new SqlConnection(SqlHelper.BuildConnectionString(config.Sql));
        await conn.OpenAsync();

        XNamespace ns = "http://docs.oasis-open.org/odata/ns/edm";

        var entitySets = metadata.Descendants(ns + "EntitySet").ToList();
        var entityTypes = metadata.Descendants(ns + "EntityType").ToList();

        foreach (var entity in config.Entities)
        {
            var entitySet = entitySets.FirstOrDefault(e => e.Attribute("Name")?.Value == entity.EntitySet);
            var entityTypeName = entitySet?.Attribute("EntityType")?.Value?.Split('.').Last();

            var entityType = entityTypes.FirstOrDefault(e => e.Attribute("Name")?.Value == entityTypeName);

            var properties = entityType?
                .Descendants(ns + "Property")
                ?? Enumerable.Empty<XElement>();


            var cols = properties.Select(p =>
            {
                var name = p.Attribute("Name")?.Value;
                var type = p.Attribute("Type")?.Value;
                return $"[{name}] {MapEdmType(type ?? "Edm.String")}";
            });

            var table = $"[raw].[{entity.Name}]";

            var sql = $@"
                IF OBJECT_ID(N'{table}', 'U') IS NULL
                BEGIN
                    CREATE TABLE {table} (
                        {string.Join(",\n", cols)}
                    )
                END";

            await new SqlCommand(sql, conn).ExecuteNonQueryAsync();
        }
    }

    public static async Task ExtractEntity(Config config, EntityConfig entity)
    {
        Console.WriteLine($"\nProcessing entity: {entity.Name}");

        var json = await ODataHelper.GetODataJson(config, entity.EntitySet, entity.Filter);

        using var doc = JsonDocument.Parse(json);
        var rows = doc.RootElement.GetProperty("value");

        Console.WriteLine($"  Rows retrieved: {rows.GetArrayLength()}");

        using var conn = new SqlConnection(SqlHelper.BuildConnectionString(config.Sql));
        await conn.OpenAsync();

        await new SqlCommand($"TRUNCATE TABLE [raw].[{entity.Name}]", conn).ExecuteNonQueryAsync();

        foreach (var row in rows.EnumerateArray())
        {
            var props = row.EnumerateObject()
                .Where(p => !p.Name.StartsWith("@"))
                .ToList();

            var cols = props.Select(p => $"[{p.Name}]");
            var parms = props.Select(p => $"@{p.Name}");

            var sql = $"INSERT INTO [raw].[{entity.Name}] ({string.Join(",", cols)}) VALUES ({string.Join(",", parms)})";

            var cmd = new SqlCommand(sql, conn);

            foreach (var p in props)
            {
                object value;

                switch (p.Value.ValueKind)
                {
                    case JsonValueKind.Null:
                        value = DBNull.Value;
                        break;

                    case JsonValueKind.Number:
                        value = p.Value.TryGetInt64(out long l) ? l : (object)p.Value.GetDecimal();
                        break;

                    case JsonValueKind.String:
                        var s = p.Value.GetString();
                        value = s ?? (object)DBNull.Value;
                        break;

                    case JsonValueKind.True:
                        value = true;
                        break;

                    case JsonValueKind.False:
                        value = false;
                        break;

                    default:
                        value = p.Value.ToString() ?? (object)DBNull.Value;
                        break;
                }

                cmd.Parameters.AddWithValue($"@{p.Name}", value);
            }

            await cmd.ExecuteNonQueryAsync();
        }

        Console.WriteLine($"  [OK] Inserted: {rows.GetArrayLength()} rows");
    }

    static string MapEdmType(string edm)
    {
        return edm switch
        {
            "Edm.String" => "NVARCHAR(MAX)",
            "Edm.Int32" => "INT",
            "Edm.Int64" => "BIGINT",
            "Edm.Decimal" => "DECIMAL(18,6)",
            "Edm.Boolean" => "BIT",
            "Edm.DateTimeOffset" => "DATETIME2",
            _ => "NVARCHAR(MAX)"
        };
    }
}