public class Config
{
    public SqlConfig Sql { get; set; } = null!;
    public ODataConfig OData { get; set; } = null!;
    public EntityConfig[] Entities { get; set; } = null!;
}

public class SqlConfig
{
    public string Server { get; set; } = null!;
    public string Database { get; set; } = null!;
    public bool UseIntegratedSecurity { get; set; }
}

public class ODataConfig
{
    public string BaseUrl { get; set; } = null!;
    public string Username { get; set; } = null!;
    public string Password { get; set; } = null!;
}

public class EntityConfig
{
    public string Name { get; set; } = null!;
    public string EntitySet { get; set; } = null!;
    public string[] Keys { get; set; } = Array.Empty<string>();
    public string StampField { get; set; } = null!;
    public string Filter { get; set; } = "";
}