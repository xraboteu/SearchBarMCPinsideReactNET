using Api.Llm;
using System.Text.Json;

namespace Api.Agents;

public class IntentRouter
{
    private readonly OllamaClient _llm;

    public IntentRouter(OllamaClient llm)
    {
        _llm = llm;
    }

    public async Task<string> RouteAsync(string userQuestion)
    {
        var prompt = $@"Analyse cette question utilisateur et réponds UNIQUEMENT avec un JSON valide contenant l'intention détectée.

Question: {userQuestion}

Réponds avec un JSON de cette forme:
{{""intent"": ""table""}} ou {{""intent"": ""chart""}}

Règles:
- Si la question demande une liste, un tableau, un top N, des données tabulaires → ""table""
- Si la question demande un graphique, un chart, une courbe, une visualisation → ""chart""
- Réponds UNIQUEMENT le JSON, sans texte avant ou après.";

        try
        {
            var response = await _llm.ChatAsync<JsonElement>(prompt);
            
            if (response.TryGetProperty("intent", out var intentProp))
            {
                var intent = intentProp.GetString() ?? "table";
                return intent == "chart" ? "chart" : "table";
            }
        }
        catch
        {
            // Fallback: détection simple par mots-clés
            var lower = userQuestion.ToLower();
            if (lower.Contains("graphique") || lower.Contains("chart") || 
                lower.Contains("courbe") || lower.Contains("visualisation"))
            {
                return "chart";
            }
        }

        return "table";
    }
}
