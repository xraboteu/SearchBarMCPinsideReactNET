using System.Text;
using System.Text.Json;

namespace Api.Mcp;

public class McpClient
{
    private readonly HttpClient _httpClient;

    public McpClient(string baseUrl)
    {
        _httpClient = new HttpClient { BaseAddress = new Uri(baseUrl) };
    }

    public async Task<SchemaResponse> GetSchemaAsync(string? traceId = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/tools/getSchema");
        if (!string.IsNullOrEmpty(traceId))
        {
            request.Headers.Add("x-trace-id", traceId);
        }

        var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
        
        var json = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<SchemaResponse>(json) 
            ?? throw new InvalidOperationException("Réponse schema invalide");
    }

    public async Task<QueryResponse> QueryAsync(string sql, Dictionary<string, object>? parameters = null, string? traceId = null)
    {
        var requestBody = new
        {
            sql,
            parameters
        };

        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var request = new HttpRequestMessage(HttpMethod.Post, "/tools/query")
        {
            Content = content
        };

        if (!string.IsNullOrEmpty(traceId))
        {
            request.Headers.Add("x-trace-id", traceId);
        }

        var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<QueryResponse>(responseJson) 
            ?? throw new InvalidOperationException("Réponse query invalide");
    }
}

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

public class QueryResponse
{
    public List<string> Columns { get; set; } = new();
    public List<List<object?>> Rows { get; set; } = new();
}
