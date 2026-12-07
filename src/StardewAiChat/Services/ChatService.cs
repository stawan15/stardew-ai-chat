using System.Collections.Concurrent;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace StardewAiChat.Services;

/// <summary>
/// Handles in-game ChatBox interception, cooldowns, word wrapping, and thread-safe output.
/// </summary>
public sealed class ChatService
{
    private static ChatService? _instance;

    private readonly ModConfig _config;
    private readonly AiClientService _aiClient;
    private readonly GameContextService _gameContext;
    private readonly IMonitor _monitor;
    private readonly ConcurrentQueue<string> _pendingMessages = new();

    private DateTime _lastRequestUtc = DateTime.MinValue;

    public ChatService(
        ModConfig config,
        AiClientService aiClient,
        GameContextService gameContext,
        IMonitor monitor)
    {
        _config = config;
        _aiClient = aiClient;
        _gameContext = gameContext;
        _monitor = monitor;
        _instance = this;
    }

    public void RegisterHarmonyPatches(Harmony harmony)
    {
        var target = AccessTools.Method(typeof(ChatBox), nameof(ChatBox.textBoxEnter));
        var postfix = AccessTools.Method(typeof(ChatService), nameof(OnTextBoxEnterPostfix));
        harmony.Patch(target, postfix: new HarmonyMethod(postfix));
    }

    private static void OnTextBoxEnterPostfix(TextBox sender)
    {
        _instance?.HandleSubmittedText(sender.Text);
    }

    private void HandleSubmittedText(string? rawText)
    {
        if (string.IsNullOrWhiteSpace(rawText))
            return;

        var prefix = _config.TriggerPrefix.Trim();
        if (!rawText.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return;

        var question = rawText[prefix.Length..].Trim();
        if (string.IsNullOrWhiteSpace(question))
            return;

        var now = DateTime.UtcNow;
        if ((now - _lastRequestUtc).TotalSeconds < _config.CooldownSeconds)
        {
            _pendingMessages.Enqueue("[AI] Please wait a moment before asking again.");
            return;
        }

        _lastRequestUtc = now;
        _pendingMessages.Enqueue("[AI] Thinking...");

        var contextSummary = _config.IncludeGameContext
            ? _gameContext.GetCurrentContextSummary()
            : null;

        _ = Task.Run(async () =>
        {
            var answer = await _aiClient.AskAsync(question, contextSummary);
            foreach (var line in WrapText(answer, _config.MaxLineLength))
            {
                _pendingMessages.Enqueue($"[AI] {line}");
            }
        });
    }

    /// <summary>
    /// Must be called on the main game thread (e.g. UpdateTicked).
    /// </summary>
    public void FlushPendingMessages()
    {
        if (Game1.chatBox is null)
            return;

        while (_pendingMessages.TryDequeue(out var message))
        {
            if (_config.BroadcastInMultiplayer && Context.IsMultiplayer)
            {
                Game1.chatBox.textBoxEnter(message);
            }
            else
            {
                Game1.chatBox.addMessage(message, Color.LightCyan);
            }
        }
    }

    private static IEnumerable<string> WrapText(string text, int maxLineLength)
    {
        if (maxLineLength <= 0 || text.Length <= maxLineLength)
        {
            yield return text;
            yield break;
        }

        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var current = "";

        foreach (var word in words)
        {
            if (current.Length + word.Length + 1 > maxLineLength)
            {
                if (current.Length > 0)
                    yield return current;
                current = word;
            }
            else
            {
                current = current.Length == 0 ? word : $"{current} {word}";
            }
        }

        if (current.Length > 0)
            yield return current;
    }
}
