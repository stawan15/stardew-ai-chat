namespace StardewAiChat.Core;

/// <summary>
/// Builds the chat completion URL from a configured base URL.
/// </summary>
public static class ApiEndpoint
{
    /// <summary>
    /// Appends <c>/chat/completions</c> to an absolute http(s) base URL.
    /// Returns false when the base URL is empty or malformed.
    /// </summary>
    public static bool TryBuild(string? baseUrl, out string chatCompletionsUrl)
    {
        var trimmed = (baseUrl ?? "").Trim();

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            chatCompletionsUrl = "";
            return false;
        }

        // Already points at the completions path (some proxies end with it).
        if (uri.AbsolutePath.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase))
        {
            chatCompletionsUrl = trimmed;
            return true;
        }

        chatCompletionsUrl = $"{trimmed.TrimEnd('/')}/chat/completions";
        return true;
    }
}
