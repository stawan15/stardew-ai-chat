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
        var trimmedInput = rawText.TrimStart();
        if (!trimmedInput.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return null;

        var question = trimmedInput[prefix.Length..].Trim();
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
    /// Returns true if the extracted question asks for a suggestion on what to do next.
    /// </summary>
    public static bool IsNextCommand(string? question)
    {
        if (string.IsNullOrWhiteSpace(question))
            return false;

        var trimmed = question.Trim();
        return trimmed.Equals("next", StringComparison.OrdinalIgnoreCase)
            || trimmed.Equals("todo", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Question sent to the model for the <c>next</c> command.</summary>
    public const string NextCommandQuestion =
        "Based on my current game state, what should I do next today? Prioritize active quests, then the most useful farm work.";
    public static bool IsAboutCommand(string? question)
    {
        if (string.IsNullOrWhiteSpace(question))
            return false;

        var trimmed = question.Trim();
        return trimmed.Equals("about", StringComparison.OrdinalIgnoreCase)
            || trimmed.Equals("credits", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Wraps text into lines not exceeding <paramref name="maxLineLength"/> characters.
    /// </summary>
    public static IReadOnlyList<string> WrapText(string text, int maxLineLength)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Array.Empty<string>();

        if (maxLineLength <= 0)
            return new[] { text };

        var lines = new List<string>();
        var paragraphs = text.Replace("\r\n", "\n").Split('\n', StringSplitOptions.RemoveEmptyEntries);

        foreach (var paragraph in paragraphs)
        {
            var words = paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var current = "";

            foreach (var word in words)
            {
                if (word.Length > maxLineLength)
                {
                    if (current.Length > 0)
                    {
                        lines.Add(current);
                        current = "";
                    }

                    for (var i = 0; i < word.Length; i += maxLineLength)
                    {
                        lines.Add(word.Substring(i, Math.Min(maxLineLength, word.Length - i)));
                    }
                    continue;
                }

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
        }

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
