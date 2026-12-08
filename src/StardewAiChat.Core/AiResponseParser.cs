using System.Text.Json;

namespace StardewAiChat.Core;

/// <summary>Why an AI response could not be used.</summary>
public enum AiResponseIssue
{
    None,
    Empty,
    Truncated,
    Malformed
}

/// <summary>Content extracted from a chat completion body, or the reason it was unusable.</summary>
public sealed record AiResponse(string? Content, AiResponseIssue Issue);

/// <summary>
/// Parses OpenAI-compatible chat completion bodies.
/// Reasoning models such as deepseek-v4.1 emit <c>reasoning_content</c> before any
/// <c>content</c>, so a small token budget can leave <c>content</c> empty with
/// <c>finish_reason: length</c> — that case is reported separately from a bad reply.
/// </summary>
public static class AiResponseParser
{
    public static AiResponse Parse(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return new AiResponse(null, AiResponseIssue.Malformed);

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(body);
        }
        catch (JsonException)
        {
            return new AiResponse(null, AiResponseIssue.Malformed);
        }

        using (document)
        {
            var root = document.RootElement;

            if (!root.TryGetProperty("choices", out var choices)
                || choices.ValueKind != JsonValueKind.Array
                || choices.GetArrayLength() == 0)
            {
                return new AiResponse(null, AiResponseIssue.Malformed);
            }

            var choice = choices[0];

            if (!choice.TryGetProperty("message", out var message) || message.ValueKind != JsonValueKind.Object)
                return new AiResponse(null, AiResponseIssue.Malformed);

            var content = message.TryGetProperty("content", out var contentElement)
                && contentElement.ValueKind == JsonValueKind.String
                    ? contentElement.GetString()
                    : null;

            if (!string.IsNullOrWhiteSpace(content))
                return new AiResponse(content.Trim(), AiResponseIssue.None);

            var hitTokenLimit = choice.TryGetProperty("finish_reason", out var finishReason)
                && finishReason.ValueKind == JsonValueKind.String
                && finishReason.GetString() == "length";

            return new AiResponse(null, hitTokenLimit ? AiResponseIssue.Truncated : AiResponseIssue.Empty);
        }
    }
}
