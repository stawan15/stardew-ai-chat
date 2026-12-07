namespace StardewAiChat.Core;

/// <summary>
/// Represents a single message in a chat completion request.
/// </summary>
public sealed record ChatMessage(string Role, string Content);
