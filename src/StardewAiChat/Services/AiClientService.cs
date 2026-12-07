using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using StardewAiChat.Core;
using StardewModdingAPI;

namespace StardewAiChat.Services;

/// <summary>
/// Async HTTP client for OpenAI-compatible and OpenCode chat completion APIs,
/// with multi-turn conversation history and in-memory TTL response caching.
/// </summary>
public sealed class AiClientService
{
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(30)
    };

    private readonly ModConfig _config;
    private readonly IMonitor _monitor;
    private readonly ITranslationHelper _translation;
    private readonly ConversationHistory _history;
    private readonly ResponseCache _cache;

    public AiClientService(ModConfig config, IMonitor monitor, ITranslationHelper translation)
    {
        _config = config;
        _monitor = monitor;
        _translation = translation;
        _history = new ConversationHistory(config.MaxHistoryTurns);
        _cache = new ResponseCache();
    }

    public void ClearMemory()
    {
        _history.Clear();
        _cache.Clear();
    }

    public async Task<string> AskAsync(string userQuestion, string? gameContext)
    {
        if (string.IsNullOrWhiteSpace(_config.ApiKey))
            return _translation.Get("chat.missing-api-key");

        var cacheKey = ResponseCache.BuildKey(userQuestion, gameContext);
        if (_config.CacheTtlSeconds > 0 && _cache.TryGet(cacheKey, out var cachedAnswer))
            return cachedAnswer;

        var messages = BuildMessagesPayload(userQuestion, gameContext);
        var endpoint = $"{_config.ApiBaseUrl.TrimEnd('/')}/chat/completions";

        var payload = new
        {
            model = _config.Model,
            messages,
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
            if (!doc.RootElement.TryGetProperty("choices", out var choices) || choices.GetArrayLength() == 0)
                return "No response from AI.";

            var content = choices[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            if (string.IsNullOrWhiteSpace(content))
                return "No response from AI.";

            var answer = content.Trim();
            _history.AddTurn(userQuestion, answer, _config.MaxHistoryTurns);

            if (_config.CacheTtlSeconds > 0)
                _cache.Set(cacheKey, answer, TimeSpan.FromSeconds(_config.CacheTtlSeconds));

            return answer;
        }
        catch (Exception ex)
        {
            _monitor.Log($"AI request exception: {ex.Message}", LogLevel.Error);
            return _translation.Get("chat.error");
        }
    }

    private object[] BuildMessagesPayload(string userQuestion, string? gameContext)
    {
        var messages = new List<object>
        {
            new { role = "system", content = ChatTextHelper.BuildSystemPrompt(gameContext) }
        };

        foreach (var turn in _history.GetSnapshot())
        {
            messages.Add(new { role = turn.Role, content = turn.Content });
        }

        messages.Add(new { role = "user", content = userQuestion });
        return messages.ToArray();
    }
}
