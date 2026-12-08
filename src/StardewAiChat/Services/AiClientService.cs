using System.Net;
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

    /// <summary>Stable session id used by OpenCode Go for routing and prompt caching.</summary>
    private readonly string _sessionId = $"ses_{Guid.NewGuid():N}";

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

    /// <param name="gameContext">Full live state sent to the model.</param>
    /// <param name="cacheSignature">
    /// Slow-changing slice of the state used for the cache key, so volatile details
    /// like the clock or money don't invalidate every repeat question. Pass null to
    /// skip caching (e.g. answers that depend on the current quest and stamina).
    /// </param>
    public async Task<string> AskAsync(string userQuestion, string? gameContext, string? cacheSignature)
    {
        var keyCheck = ApiKeyValidator.Validate(_config.Provider, _config.ApiKey);
        if (keyCheck.Issue == ApiKeyIssue.Missing)
            return _translation.Get("chat.missing-api-key");

        if (keyCheck.Issue == ApiKeyIssue.InvalidFormat)
        {
            _monitor.Log($"API key looks wrong for {_config.Provider}: {keyCheck.Detail}", LogLevel.Warn);
            return _translation.Get("chat.invalid-api-key", new { detail = keyCheck.Detail ?? "" });
        }

        if (!ApiEndpoint.TryBuild(_config.ApiBaseUrl, out var endpoint))
        {
            _monitor.Log($"Invalid API base URL: '{_config.ApiBaseUrl}'", LogLevel.Warn);
            return _translation.Get("chat.invalid-base-url", new { url = _config.ApiBaseUrl });
        }

        // A null signature means the answer depends on volatile state, so don't cache it.
        if (_config.CacheTtlSeconds > 0 && cacheSignature is not null)
        {
            var cacheKey = ResponseCache.BuildKey(userQuestion, cacheSignature);
            if (_cache.TryGet(cacheKey, out var cachedAnswer))
                return cachedAnswer;
        }

        var messages = BuildMessagesPayload(userQuestion, gameContext);

        var payload = new
        {
            model = _config.Model,
            messages,

            // Reasoning models spend tokens on hidden reasoning before any visible
            // reply, so a small budget yields an empty answer.
            max_tokens = 1200,
            temperature = 0.4
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _config.ApiKey);
        ApplyProviderHeaders(request);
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
                _monitor.Log($"AI API error ({(int)response.StatusCode}) from {endpoint}: {body}", LogLevel.Warn);

                if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                    return _translation.Get("chat.rejected-api-key", new { provider = _config.Provider });

                return _translation.Get("chat.request-failed", new { code = (int)response.StatusCode });
            }

            var parsed = AiResponseParser.Parse(body);
            if (parsed.Issue == AiResponseIssue.Truncated)
            {
                _monitor.Log($"AI reply was cut off before any text (model {_config.Model} likely a reasoning model with a too-small token budget).", LogLevel.Warn);
                return _translation.Get("chat.token-limit");
            }

            if (parsed.Issue != AiResponseIssue.None)
                return _translation.Get("chat.empty-response");

            var answer = parsed.Content!;
            _history.AddTurn(userQuestion, answer, _config.MaxHistoryTurns);

            // Don't reuse a state-specific answer once the state has moved on.
            if (_config.CacheTtlSeconds > 0 && cacheSignature is not null)
            {
                var cacheKey = ResponseCache.BuildKey(userQuestion, cacheSignature);
                _cache.Set(cacheKey, answer, TimeSpan.FromSeconds(_config.CacheTtlSeconds));
            }

            return answer;
        }
        catch (Exception ex)
        {
            _monitor.Log($"AI request exception: {ex.Message}", LogLevel.Error);
            return _translation.Get("chat.error");
        }
    }

    /// <summary>
    /// OpenCode expects a client-specific user agent, and OpenCode Go also needs a
    /// stable session id so requests can be routed and prompt-cached.
    /// </summary>
    private void ApplyProviderHeaders(HttpRequestMessage request)
    {
        var info = ProviderCatalog.Get(_config.Provider);

        if (info.IsOpenCode)
            request.Headers.TryAddWithoutValidation("User-Agent", "stardew-ai-chat/0.1.1");

        if (info.RequiresSessionId)
            request.Headers.TryAddWithoutValidation("x-opencode-session", _sessionId);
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
