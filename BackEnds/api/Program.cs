using Api.Agents;
using Api.Llm;
using Api.Mcp;
using Api.Models;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

app.UseCors();

// Configuration
var ollamaUrl = Environment.GetEnvironmentVariable("OLLAMA_URL") ?? "http://localhost:11434";
var mcpUrl = Environment.GetEnvironmentVariable("MCP_URL") ?? "http://mcp-sqlserver-dotnet:4000";
var ollamaModel = Environment.GetEnvironmentVariable("OLLAMA_MODEL") ?? "qwen2.5:7b-instruct";

// Clients
var ollamaClient = new OllamaClient(ollamaUrl, ollamaModel);
var mcpClient = new McpClient(mcpUrl);

// Agents
var intentRouter = new IntentRouter(ollamaClient);
var tableAgent = new TableAgent(ollamaClient, mcpClient);
var chartAgent = new ChartAgent(ollamaClient, mcpClient);

// Healthcheck
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// Endpoint principal
app.MapPost("/ask", async (HttpRequest request) =>
{
    try
    {
        var body = await new StreamReader(request.Body).ReadToEndAsync();
        var json = JsonSerializer.Deserialize<JsonElement>(body);
        
        if (!json.TryGetProperty("question", out var questionProp))
        {
            return Results.BadRequest(new { error = "Le paramètre 'question' est requis" });
        }

        var question = questionProp.GetString() ?? "";
        var traceId = Guid.NewGuid().ToString();

        // Router: détecter l'intention
        var intent = await intentRouter.RouteAsync(question);

        // Exécuter l'agent approprié
        AgentResult result;
        if (intent == "chart")
        {
            result = await chartAgent.ExecuteAsync(question, traceId);
        }
        else
        {
            result = await tableAgent.ExecuteAsync(question, traceId);
        }

        if (!result.Success || result.QueryResult == null)
        {
            return Results.BadRequest(new { error = "Impossible de générer une réponse" });
        }

        // Assembler le UiPlan
        var finalJson = result.FinalResponse;
        var kind = finalJson.TryGetProperty("kind", out var kindProp) ? kindProp.GetString() ?? "table" : "table";
        var title = finalJson.TryGetProperty("title", out var titleProp) ? titleProp.GetString() ?? "" : "";
        var view = finalJson.TryGetProperty("view", out var viewProp) ? viewProp : JsonSerializer.Deserialize<JsonElement>("{}");

        var viewSpec = JsonSerializer.Deserialize<ViewSpec>(view.GetRawText()) ?? new ViewSpec();
        
        // S'assurer que les colonnes sont disponibles dans la vue (pour table et chart)
        if (viewSpec.Columns == null || viewSpec.Columns.Count == 0)
        {
            viewSpec.Columns = result.QueryResult.Columns;
        }

        var uiPlan = new UiPlan
        {
            Kind = kind,
            Title = title,
            View = viewSpec,
            Data = result.QueryResult.Rows,
            TraceId = traceId
        };

        return Results.Ok(uiPlan);
    }
    catch (Exception ex)
    {
        return Results.Json(new { error = ex.Message }, statusCode: 500);
    }
});

app.Run();
