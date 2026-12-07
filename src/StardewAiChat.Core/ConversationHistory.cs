namespace StardewAiChat.Core;

/// <summary>
/// Thread-safe, bounded conversation history for multi-turn AI chat.
/// </summary>
public sealed class ConversationHistory
{
    private readonly object _lock = new();
    private readonly List<ChatMessage> _messages = new();
    private readonly int _maxTurns;

    public ConversationHistory(int maxTurns = 5)
    {
        _maxTurns = Math.Max(0, maxTurns);
    }

    public int MessageCount
    {
        get
        {
            lock (_lock)
                return _messages.Count;
        }
    }

    public void AddTurn(string userMessage, string assistantMessage, int? maxTurnsOverride = null)
    {
        var effectiveMaxTurns = Math.Max(0, maxTurnsOverride ?? _maxTurns);
        if (effectiveMaxTurns == 0)
        {
            Clear();
            return;
        }

        lock (_lock)
        {
            _messages.Add(new ChatMessage("user", userMessage));
            _messages.Add(new ChatMessage("assistant", assistantMessage));

            var maxMessages = effectiveMaxTurns * 2;
            while (_messages.Count > maxMessages)
            {
                _messages.RemoveAt(0);
            }
        }
    }

    public IReadOnlyList<ChatMessage> GetSnapshot()
    {
        lock (_lock)
            return _messages.ToArray();
    }

    public void Clear()
    {
        lock (_lock)
            _messages.Clear();
    }
}
