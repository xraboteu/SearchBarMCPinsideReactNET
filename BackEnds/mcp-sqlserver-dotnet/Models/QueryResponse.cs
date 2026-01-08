namespace Mcp.SqlServer.Models;

public class QueryResponse
{
    public List<string> Columns { get; set; } = new();
    public List<List<object?>> Rows { get; set; } = new();
}
