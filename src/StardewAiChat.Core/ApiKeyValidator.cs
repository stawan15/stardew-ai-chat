namespace StardewAiChat.Core;

/// <summary>Outcome of a pre-flight API key check.</summary>
public enum ApiKeyIssue
{
    None,
    Missing,
    InvalidFormat
}

/// <summary>Result of validating an API key for a provider.</summary>
public sealed record ApiKeyCheck(ApiKeyIssue Issue, string? Detail = null);

/// <summary>
/// Cheap local checks that catch obvious key mistakes before a request is sent.
/// A key that passes is still verified by the provider (401/403).
/// </summary>
public static class ApiKeyValidator
{
    public static ApiKeyCheck Validate(AiProvider provider, string? apiKey)
    {
        var key = (apiKey ?? "").Trim();

        // The local Ollama server ignores the key entirely.
        if (provider == AiProvider.Ollama)
            return new ApiKeyCheck(ApiKeyIssue.None);

        if (key.Length == 0)
            return new ApiKeyCheck(ApiKeyIssue.Missing);

        if (key.Contains("YOUR_API_KEY", StringComparison.OrdinalIgnoreCase) || key is "sk-..." or "your-api-key")
            return new ApiKeyCheck(ApiKeyIssue.InvalidFormat, "this is the placeholder from the example config");

        var detected = DetectProvider(key);
        if (detected is not null && !SameProviderFamily(detected.Value, provider))
        {
            return new ApiKeyCheck(
                ApiKeyIssue.InvalidFormat,
                $"this looks like a {ProviderCatalog.Get(detected.Value).DisplayName} key, so the provider should be {detected.Value}"
            );
        }

        var expectedPrefix = ExpectedPrefix(provider);
        if (expectedPrefix is not null && !key.StartsWith(expectedPrefix, StringComparison.Ordinal))
            return new ApiKeyCheck(ApiKeyIssue.InvalidFormat, $"keys for {ProviderCatalog.Get(provider).DisplayName} start with '{expectedPrefix}'");

        if (provider == AiProvider.Custom && key.Length < 8)
            return new ApiKeyCheck(ApiKeyIssue.InvalidFormat, "the key is shorter than any provider issues");

        return new ApiKeyCheck(ApiKeyIssue.None);
    }

    private static string? ExpectedPrefix(AiProvider provider)
    {
        return provider switch
        {
            AiProvider.OpenAI => "sk-",
            AiProvider.OpenRouter => "sk-or-",
            AiProvider.Gemini => "AIza",
            AiProvider.OpenCode or AiProvider.OpenCodeGo => "oc_sk_",
            _ => null
        };
    }

    /// <summary>Console and Go share the same key format, so either key works with either endpoint.</summary>
    private static bool SameProviderFamily(AiProvider left, AiProvider right)
    {
        static bool IsOpenCode(AiProvider p) => p is AiProvider.OpenCode or AiProvider.OpenCodeGo;
        return left == right || (IsOpenCode(left) && IsOpenCode(right));
    }

    /// <summary>Infers the provider a key likely belongs to from its prefix.</summary>
    private static AiProvider? DetectProvider(string key)
    {
        if (key.StartsWith("oc_sk_", StringComparison.Ordinal))
            return AiProvider.OpenCode;

        if (key.StartsWith("sk-or-", StringComparison.Ordinal))
            return AiProvider.OpenRouter;

        if (key.StartsWith("sk-", StringComparison.Ordinal))
            return AiProvider.OpenAI;

        if (key.StartsWith("AIza", StringComparison.Ordinal))
            return AiProvider.Gemini;

        return null;
    }
}
