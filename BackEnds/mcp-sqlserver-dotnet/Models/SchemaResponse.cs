namespace Mcp.SqlServer.Models;

public class SchemaResponse
{
    public List<SchemaColumn> Schema { get; set; } = new();
}

public class SchemaColumn
{
    public string TABLE_SCHEMA { get; set; } = string.Empty;
    public string TABLE_NAME { get; set; } = string.Empty;
    public string COLUMN_NAME { get; set; } = string.Empty;
    public string DATA_TYPE { get; set; } = string.Empty;
    public string IS_NULLABLE { get; set; } = string.Empty;
}
