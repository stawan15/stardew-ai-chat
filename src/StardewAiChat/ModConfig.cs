using StardewAiChat.Core;

namespace StardewAiChat;

/// <summary>
/// Configuration options for the Stardew AI Chat mod.
/// </summary>
public sealed class ModConfig
{
    /// <summary>Provider used to pre-fill the base URL, default model, and key format checks.</summary>
    public AiProvider Provider { get; set; } = AiProvider.OpenAI;

    /// <summary>Base URL for an OpenAI-compatible or OpenCode API endpoint.</summary>
    public string ApiBaseUrl { get; set; } = "https://api.openai.com/v1";

    /// <summary>API key used to authenticate requests.</summary>
    public string ApiKey { get; set; } = "";

    /// <summary>Model identifier to request from the API.</summary>
    public string Model { get; set; } = "gpt-4o-mini";

    /// <summary>Chat prefix that triggers the AI assistant.</summary>
    public string TriggerPrefix { get; set; } = "!ai";

    /// <summary>Whether to attach live in-game state (season, day, weather, location) to prompts.</summary>
    public bool IncludeGameContext { get; set; } = true;

    /// <summary>Whether to broadcast AI responses to all players in multiplayer.</summary>
    public bool BroadcastInMultiplayer { get; set; } = false;

    /// <summary>Minimum seconds between AI requests.</summary>
    public int CooldownSeconds { get; set; } = 3;

    /// <summary>Maximum characters per line when wrapping chat output.</summary>
    public int MaxLineLength { get; set; } = 60;

    /// <summary>Number of previous Q&A turns remembered for follow-up questions.</summary>
    public int MaxHistoryTurns { get; set; } = 5;

    /// <summary>Cache duration in seconds for identical questions (0 = disabled).</summary>
    public int CacheTtlSeconds { get; set; } = 300;

    /// <summary>Resets all properties in place so existing service references stay synchronized.</summary>
    public void ResetToDefaults()
    {
        var defaults = new ModConfig();
        Provider = defaults.Provider;
        ApiBaseUrl = defaults.ApiBaseUrl;
        ApiKey = defaults.ApiKey;
        Model = defaults.Model;
        TriggerPrefix = defaults.TriggerPrefix;
        IncludeGameContext = defaults.IncludeGameContext;
        BroadcastInMultiplayer = defaults.BroadcastInMultiplayer;
        CooldownSeconds = defaults.CooldownSeconds;
        MaxLineLength = defaults.MaxLineLength;
        MaxHistoryTurns = defaults.MaxHistoryTurns;
        CacheTtlSeconds = defaults.CacheTtlSeconds;
    }
}
