namespace StardewAiChat.Core;

/// <summary>
/// Pure helper utilities for formatting chat messages and AI prompts without game-engine dependencies.
/// </summary>
public static class ChatTextHelper
{
    /// <summary>
    /// Extracts the user's question if the input starts with the configured trigger prefix.
    /// Returns null if the message does not match or has no question text.
    /// </summary>
    public static string? ExtractQuestion(string? rawText, string triggerPrefix)
    {
        if (string.IsNullOrWhiteSpace(rawText) || string.IsNullOrWhiteSpace(triggerPrefix))
            return null;

        var prefix = triggerPrefix.Trim();
        if (!rawText.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return null;

        var question = rawText[prefix.Length..].Trim();
        return string.IsNullOrWhiteSpace(question) ? null : question;
    }

    /// <summary>
    /// Returns true if the extracted question is a command to clear conversation history and cache.
    /// </summary>
    public static bool IsClearCommand(string? question)
    {
        if (string.IsNullOrWhiteSpace(question))
            return false;

        var trimmed = question.Trim();
        return trimmed.Equals("clear", StringComparison.OrdinalIgnoreCase)
            || trimmed.Equals("reset", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Wraps text into lines not exceeding <paramref name="maxLineLength"/> characters.
    /// </summary>
    public static IReadOnlyList<string> WrapText(string text, int maxLineLength)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Array.Empty<string>();

        if (maxLineLength <= 0 || text.Length <= maxLineLength)
            return new[] { text };

        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var lines = new List<string>();
        var current = "";

        foreach (var word in words)
        {
            if (current.Length + word.Length + 1 > maxLineLength)
            {
                if (current.Length > 0)
                    lines.Add(current);
                current = word;
            }
            else
            {
                current = current.Length == 0 ? word : $"{current} {word}";
            }
        }

        if (current.Length > 0)
            lines.Add(current);

        return lines;
    }

    /// <summary>
    /// Builds the system prompt for the Stardew Valley AI assistant, optionally including live game state.
    /// </summary>
    public static string BuildSystemPrompt(string? gameContext)
    {
        const string basePrompt =
            "You are a concise Stardew Valley assistant inside the in-game chat box. " +
            "Answer accurately for Stardew Valley 1.6+. Keep replies under 3 short sentences, " +
            "plain text only (no markdown, no bullet lists, no bold/headers). " +
            "Reply in the same language as the user's question.";

        return string.IsNullOrWhiteSpace(gameContext)
            ? basePrompt
            : $"{basePrompt}\n\nCurrent game state: {gameContext}";
    }
}
