namespace Mcp.SqlServer.Models;

public class QueryRequest
{
    public string Sql { get; set; } = string.Empty;
    public Dictionary<string, object>? Parameters { get; set; }
}
