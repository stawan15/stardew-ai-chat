using System.Collections.Concurrent;

namespace StardewAiChat.Core;

/// <summary>
/// Thread-safe in-memory TTL cache for AI responses to reduce redundant API calls.
/// </summary>
public sealed class ResponseCache
{
    private sealed record CacheEntry(string Value, DateTimeOffset ExpiresAtUtc);

    private readonly ConcurrentDictionary<string, CacheEntry> _entries = new();
    private readonly Func<DateTimeOffset> _utcNow;

    public ResponseCache(Func<DateTimeOffset>? utcNowProvider = null)
    {
        _utcNow = utcNowProvider ?? (() => DateTimeOffset.UtcNow);
    }

    public static string BuildKey(string question, string? gameContext)
    {
        var q = question.Trim().ToLowerInvariant();
        var ctx = string.IsNullOrWhiteSpace(gameContext) ? "" : gameContext.Trim().ToLowerInvariant();
        return $"{q}||{ctx}";
    }

    public bool TryGet(string key, out string response)
    {
        if (_entries.TryGetValue(key, out var entry))
        {
            if (_utcNow() < entry.ExpiresAtUtc)
            {
                response = entry.Value;
                return true;
            }

            _entries.TryRemove(key, out _);
        }

        response = "";
        return false;
    }

    public void Set(string key, string response, TimeSpan ttl)
    {
        if (ttl <= TimeSpan.Zero || string.IsNullOrWhiteSpace(response))
            return;

        _entries[key] = new CacheEntry(response, _utcNow().Add(ttl));
    }

    public void Clear()
    {
        _entries.Clear();
    }
}
