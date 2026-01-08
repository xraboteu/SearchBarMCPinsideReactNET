using Api.Llm;
using Api.Mcp;
using System.Text.Json;

namespace Api.Agents;

public class ChartAgent
{
    private readonly OllamaClient _llm;
    private readonly McpClient _mcp;
    private const int MaxIterations = 10;

    public ChartAgent(OllamaClient llm, McpClient mcp)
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
                return await FallbackChartAsync(userQuestion, traceId);
            }
        }

        return await FallbackChartAsync(userQuestion, traceId);
    }

    private string BuildPrompt(List<string> messages, bool hasSchema)
    {
        var context = string.Join("\n", messages.Select((m, i) => $"Message {i}: {m}"));
        
        var schemaHint = hasSchema 
            ? "Tu as déjà le schéma de la base. Utilise-le pour construire ta requête SQL."
            : "Tu peux d'abord demander le schéma avec {\"tool\": \"getSchema\"}.";

        return $@"Tu es un agent SQL qui répond à des questions sur la base AdventureWorks2022 pour créer des graphiques.

Contexte de la conversation:
{context}

{schemaHint}

Pour répondre, tu dois:
1. Si tu n'as pas le schéma, demande-le avec: {{""tool"": ""getSchema""}}
2. Si tu as besoin de données, exécute une requête avec: {{""tool"": ""query"", ""sql"": ""SELECT ..."", ""parameters"": {{""year"": 2014}}}}
3. Une fois que tu as les données, réponds avec: {{""final"": {{""kind"": ""chart"", ""title"": ""Titre"", ""view"": {{""xAxis"": ""col1"", ""yAxis"": ""col2""}}}}}}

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

    private async Task<AgentResult> FallbackChartAsync(string userQuestion, string traceId)
    {
        // Fallback: requête CA par mois avec paramètres
        var sql = @"SELECT 
            MONTH(OrderDate) AS Month,
            SUM(SubTotal) AS TotalSales
        FROM Sales.SalesOrderHeader
        WHERE YEAR(OrderDate) = @year
        GROUP BY MONTH(OrderDate)
        ORDER BY Month";

        var parameters = new Dictionary<string, object> { { "year", 2014 } };
        var queryResult = await _mcp.QueryAsync(sql, parameters, traceId);
        
        return new AgentResult
        {
            Success = true,
            FinalResponse = JsonSerializer.Deserialize<JsonElement>(
                $@"{{""kind"": ""chart"", ""title"": ""CA par mois en 2014"", ""view"": {{""xAxis"": ""Month"", ""yAxis"": ""TotalSales""}}}}"),
            QueryResult = queryResult
        };
    }
}
