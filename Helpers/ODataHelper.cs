using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Xml.Linq;

public static class ODataHelper
{
    public static async Task<string> GetODataJson(Config config, string entitySet, string filter)
    {
        using var client = new HttpClient();

        var auth = Encoding.ASCII.GetBytes($"{config.OData.Username}:{config.OData.Password}");
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Basic", Convert.ToBase64String(auth));

        var url = $"{config.OData.BaseUrl}/{entitySet}?$top=1000";

        if (!string.IsNullOrEmpty(filter))
            url += $"&$filter={filter}";

        Console.WriteLine($"  OData URL: {url}");

        return await client.GetStringAsync(url);
    }

    public static async Task<XDocument> GetMetadata(Config config)
    {
        using var client = new HttpClient();

        var auth = Encoding.ASCII.GetBytes($"{config.OData.Username}:{config.OData.Password}");
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Basic", Convert.ToBase64String(auth));

        var baseRoot = config.OData.BaseUrl.Split("/Company")[0];

        var xml = await client.GetStringAsync($"{baseRoot}/$metadata");

        return XDocument.Parse(xml);
    }
}