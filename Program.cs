using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

class Program
{
    static async Task<int> Main(string[] args)
    {
        var sw = Stopwatch.StartNew();

        Console.WriteLine("\n========================================================");
        Console.WriteLine($"ETL START: {DateTime.Now}");

        var config = LoadConfig();

        await SqlHelper.EnsureDatabaseExists(config.Sql);
        await SqlHelper.EnsureSchemas(config.Sql);

        var metadata = await ODataHelper.GetMetadata(config);
        await EtlProcessor.CreateRawTables(config, metadata);

        foreach (var e in config.Entities)
            await EtlProcessor.ExtractEntity(config, e);

        Console.WriteLine($"[OK] Run complete in {sw.Elapsed}");

        return 0;
    }

    static Config LoadConfig()
    {
        var json = File.ReadAllText("appsettings.json");

        return JsonSerializer.Deserialize<Config>(json,
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? throw new Exception("Invalid config");
    }
}