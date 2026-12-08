namespace StardewAiChat.Core;

/// <summary>
/// OpenAI-compatible providers with known endpoints.
/// </summary>
public enum AiProvider
{
    OpenAI,
    OpenRouter,
    Ollama,
    Gemini,
    OpenCode,
    OpenCodeGo,
    Custom
}

/// <summary>
/// Static endpoint and model defaults for a single provider.
/// </summary>
public sealed record ProviderInfo(AiProvider Provider, string DisplayName, string? BaseUrl, string? DefaultModel)
{
    /// <summary>Whether the user must supply the base URL and model themselves.</summary>
    public bool IsCustom => Provider == AiProvider.Custom;

    /// <summary>OpenCode Go requires an <c>x-opencode-session</c> header on every request.</summary>
    public bool RequiresSessionId => Provider == AiProvider.OpenCodeGo;

    /// <summary>OpenCode endpoints expect a client-specific user agent rather than a library default.</summary>
    public bool IsOpenCode => Provider is AiProvider.OpenCode or AiProvider.OpenCodeGo;
}

/// <summary>
/// Lookup table used to auto-fill the base URL and model when a provider is selected.
/// </summary>
public static class ProviderCatalog
{
    public static IReadOnlyList<ProviderInfo> All { get; } = new[]
    {
        new ProviderInfo(AiProvider.OpenAI, "OpenAI", "https://api.openai.com/v1", "gpt-4o-mini"),
        new ProviderInfo(AiProvider.OpenRouter, "OpenRouter", "https://openrouter.ai/api/v1", "google/gemini-2.0-flash-001"),
        new ProviderInfo(AiProvider.Ollama, "Ollama (local)", "http://localhost:11434/v1", "llama3.1"),
        new ProviderInfo(AiProvider.Gemini, "Google Gemini", "https://generativelanguage.googleapis.com/v1beta/openai", "gemini-2.0-flash"),
        new ProviderInfo(AiProvider.OpenCode, "OpenCode Zen", "https://opencode.ai/inference/openai/v1", "deepseek-v4.1-flash"),
        new ProviderInfo(AiProvider.OpenCodeGo, "OpenCode Go", "https://opencode.ai/inference/go/openai/v1", "deepseek-v4.1-flash"),
        new ProviderInfo(AiProvider.Custom, "Custom endpoint", null, null)
    };

    /// <summary>Provider names in catalog order, for config menus.</summary>
    public static string[] Names { get; } = All.Select(info => info.Provider.ToString()).ToArray();

    public static ProviderInfo Get(AiProvider provider)
    {
        foreach (var info in All)
        {
            if (info.Provider == provider)
                return info;
        }

        return All[0];
    }

    /// <summary>Parses a provider name, falling back to OpenAI for unknown values.</summary>
    public static AiProvider Parse(string? name)
    {
        foreach (var info in All)
        {
            if (string.Equals(info.Provider.ToString(), name?.Trim(), StringComparison.OrdinalIgnoreCase))
                return info.Provider;
        }

        return AiProvider.OpenAI;
    }

    /// <summary>
    /// Returns the endpoint and model for a provider. Custom keeps whatever the user typed.
    /// </summary>
    public static (string BaseUrl, string Model) Apply(AiProvider provider, string currentBaseUrl, string currentModel)
    {
        var info = Get(provider);
        return info.IsCustom
            ? (currentBaseUrl, currentModel)
            : (info.BaseUrl!, info.DefaultModel!);
    }

    /// <summary>
    /// Repairs a config saved before a provider was selected, where the base URL still
    /// points at a different provider. The user's own Custom endpoint is never touched.
    /// </summary>
    public static void Normalize(AiProvider provider, ref string baseUrl, ref string model)
    {
        var info = Get(provider);
        if (info.IsCustom)
            return;

        if (Uri.TryCreate((baseUrl ?? "").Trim(), UriKind.Absolute, out var current)
            && Uri.TryCreate(info.BaseUrl, UriKind.Absolute, out var expected)
            && current.Authority != expected.Authority)
        {
            // The whole provider block is inconsistent, so reset both fields together.
            baseUrl = info.BaseUrl!;
            model = info.DefaultModel!;
            return;
        }

        if (string.IsNullOrWhiteSpace(model))
            model = info.DefaultModel!;
    }
}
