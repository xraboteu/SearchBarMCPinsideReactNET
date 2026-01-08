using System.Text;
using System.Text.Json;

namespace Api.Llm;

public class OllamaClient
{
    private readonly HttpClient _httpClient;
    private readonly string _model;

    public OllamaClient(string baseUrl, string model)
    {
        _httpClient = new HttpClient { BaseAddress = new Uri(baseUrl) };
        _model = model;
    }

    public async Task<T> ChatAsync<T>(string prompt, bool jsonMode = true)
    {
        var requestBody = new
        {
            model = _model,
            messages = new[]
            {
                new { role = "user", content = prompt }
            },
            stream = false,
            format = jsonMode ? "json" : null
        };

        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync("/api/chat", content);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync();
        var responseObj = JsonSerializer.Deserialize<JsonElement>(responseJson);

        if (responseObj.TryGetProperty("message", out var message) &&
            message.TryGetProperty("content", out var contentProp))
        {
            var contentStr = contentProp.GetString() ?? "{}";
            return JsonSerializer.Deserialize<T>(contentStr) 
                ?? throw new InvalidOperationException("Réponse LLM invalide");
        }

        throw new InvalidOperationException("Format de réponse Ollama inattendu");
    }
}
