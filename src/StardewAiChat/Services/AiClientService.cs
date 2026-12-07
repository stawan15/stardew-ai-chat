using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using StardewModdingAPI;

namespace StardewAiChat.Services;

/// <summary>
/// Async HTTP client for OpenAI-compatible and OpenCode chat completion APIs.
/// </summary>
public sealed class AiClientService
{
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(30)
    };

    private readonly ModConfig _config;
    private readonly IMonitor _monitor;

    public AiClientService(ModConfig config, IMonitor monitor)
    {
        _config = config;
        _monitor = monitor;
    }

    public async Task<string> AskAsync(string userQuestion, string? gameContext)
    {
        if (string.IsNullOrWhiteSpace(_config.ApiKey))
        {
            return "API key is not configured. Please set ApiKey in config.json.";
        }

        var systemPrompt = BuildSystemPrompt(gameContext);
        var endpoint = $"{_config.ApiBaseUrl.TrimEnd('/')}/chat/completions";

        var payload = new
        {
            model = _config.Model,
            messages = new object[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userQuestion }
            },
            max_tokens = 250,
            temperature = 0.4
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _config.ApiKey);
        request.Content = new StringContent(
            JsonSerializer.Serialize(payload),
            Encoding.UTF8,
            "application/json"
        );

        try
        {
            using var response = await HttpClient.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _monitor.Log($"AI API error ({(int)response.StatusCode}): {body}", LogLevel.Warn);
                return $"AI request failed ({(int)response.StatusCode}).";
            }

            using var doc = JsonDocument.Parse(body);
            var content = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            return string.IsNullOrWhiteSpace(content)
                ? "No response from AI."
                : content.Trim();
        }
        catch (Exception ex)
        {
            _monitor.Log($"AI request exception: {ex.Message}", LogLevel.Error);
            return "Error contacting AI service.";
        }
    }

    private static string BuildSystemPrompt(string? gameContext)
    {
        var basePrompt =
            "You are a concise Stardew Valley assistant inside the in-game chat box. " +
            "Answer accurately for Stardew Valley 1.6+. Keep replies under 3 short sentences, " +
            "plain text only (no markdown, no bullet lists, no bold/headers). " +
            "Reply in the same language as the user's question.";

        return string.IsNullOrWhiteSpace(gameContext)
            ? basePrompt
            : $"{basePrompt}\n\nCurrent game state: {gameContext}";
    }
}
