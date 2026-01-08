using Api.Llm;
using Api.Mcp;
using System.Text.Json;

namespace Api.Agents;

public class TableAgent
{
    private readonly OllamaClient _llm;
    private readonly McpClient _mcp;
    private const int MaxIterations = 10;

    public TableAgent(OllamaClient llm, McpClient mcp)
    {
        _llm = llm;
        _mcp = mcp;
    }

    public async Task<AgentResult> ExecuteAsync(string userQuestion, string traceId)
    {
        var messages = new List<string> { userQuestion };
        var schemaFetched = false;

        for (int i = 0; i < MaxIterations; i++)
        {
            var prompt = BuildPrompt(messages, schemaFetched);
            var response = await _llm.ChatAsync<JsonElement>(prompt);

            // Vérifier si c'est un tool call
            if (response.TryGetProperty("tool", out var toolProp))
            {
                var tool = toolProp.GetString();
                
                if (tool == "getSchema")
                {
                    var schemaResult = await _mcp.GetSchemaAsync(traceId);
                    messages.Add($"Schema: {JsonSerializer.Serialize(schemaResult)}");
                    schemaFetched = true;
                    continue;
                }
                
                if (tool == "query" && response.TryGetProperty("sql", out var sqlProp))
                {
                    var sql = sqlProp.GetString() ?? "";
                    var parameters = new Dictionary<string, object>();
                    
                    if (response.TryGetProperty("parameters", out var paramsProp))
                    {
                        foreach (var param in paramsProp.EnumerateObject())
                        {
                            parameters[param.Name] = param.Value.GetString() ?? "";
                        }
                    }

                    try
                    {
                        var queryResult = await _mcp.QueryAsync(sql, parameters, traceId);
                        messages.Add($"Query result: {JsonSerializer.Serialize(queryResult)}");
                        continue;
                    }
                    catch (Exception ex)
                    {
                        messages.Add($"Query error: {ex.Message}");
                        continue;
                    }
                }
            }

            // Vérifier si c'est la réponse finale
            if (response.TryGetProperty("final", out var finalProp))
            {
                return new AgentResult
                {
                    Success = true,
                    FinalResponse = finalProp,
                    QueryResult = await GetLastQueryResultAsync(messages)
                };
            }

            // Si aucune action claire, essayer de forcer une requête par défaut
            if (i == MaxIterations - 1)
            {
                return await FallbackTableAsync(userQuestion, traceId);
            }
        }

        return await FallbackTableAsync(userQuestion, traceId);
    }

    private string BuildPrompt(List<string> messages, bool hasSchema)
    {
        var context = string.Join("\n", messages.Select((m, i) => $"Message {i}: {m}"));
        
        var schemaHint = hasSchema 
            ? "Tu as déjà le schéma de la base. Utilise-le pour construire ta requête SQL."
            : "Tu peux d'abord demander le schéma avec {\"tool\": \"getSchema\"}.";

        return $@"Tu es un agent SQL qui répond à des questions sur la base AdventureWorks2022.

Contexte de la conversation:
{context}

{schemaHint}

Pour répondre, tu dois:
1. Si tu n'as pas le schéma, demande-le avec: {{""tool"": ""getSchema""}}
2. Si tu as besoin de données, exécute une requête avec: {{""tool"": ""query"", ""sql"": ""SELECT ..."", ""parameters"": {{""year"": 2014, ""top"": 10}}}}
3. Une fois que tu as les données, réponds avec: {{""final"": {{""kind"": ""table"", ""title"": ""Titre"", ""view"": {{""columns"": [""col1"", ""col2""]}}}}}}

Réponds UNIQUEMENT avec un JSON valide, sans texte avant ou après.";
    }

    private async Task<QueryResponse?> GetLastQueryResultAsync(List<string> messages)
    {
        // Chercher le dernier résultat de query dans les messages
        for (int i = messages.Count - 1; i >= 0; i--)
        {
            if (messages[i].StartsWith("Query result:"))
            {
                var json = messages[i].Replace("Query result: ", "");
                return JsonSerializer.Deserialize<QueryResponse>(json);
            }
        }
        return null;
    }

    private async Task<AgentResult> FallbackTableAsync(string userQuestion, string traceId)
    {
        // Fallback: requête simple top produits avec paramètres
        var sql = @"SELECT TOP 10 
            p.Name AS ProductName,
            SUM(sod.OrderQty) AS TotalQuantity
        FROM Sales.SalesOrderDetail sod
        INNER JOIN Production.Product p ON sod.ProductID = p.ProductID
        INNER JOIN Sales.SalesOrderHeader soh ON sod.SalesOrderID = soh.SalesOrderID
        WHERE YEAR(soh.OrderDate) = @year
        GROUP BY p.Name
        ORDER BY TotalQuantity DESC";

        var parameters = new Dictionary<string, object> { { "year", 2014 } };
        var queryResult = await _mcp.QueryAsync(sql, parameters, traceId);
        
        return new AgentResult
        {
            Success = true,
            FinalResponse = JsonSerializer.Deserialize<JsonElement>(
                $@"{{""kind"": ""table"", ""title"": ""Top 10 produits les plus vendus en 2014"", ""view"": {{""columns"": [""ProductName"", ""TotalQuantity""]}}}}"),
            QueryResult = queryResult
        };
    }
}

public class AgentResult
{
    public bool Success { get; set; }
    public JsonElement FinalResponse { get; set; }
    public QueryResponse? QueryResult { get; set; }
}
