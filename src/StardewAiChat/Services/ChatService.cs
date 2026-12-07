using System.Collections.Concurrent;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewAiChat.Core;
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
        var prefix = AccessTools.Method(typeof(ChatService), nameof(OnTextBoxEnterPrefix));
        harmony.Patch(target, prefix: new HarmonyMethod(prefix));
    }

    private static void OnTextBoxEnterPrefix(TextBox sender)
    {
        _instance?.HandleSubmittedText(sender.Text);
    }

    private void HandleSubmittedText(string? rawText)
    {
        var question = ChatTextHelper.ExtractQuestion(rawText, _config.TriggerPrefix);
        if (question is null)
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
            foreach (var line in ChatTextHelper.WrapText(answer, _config.MaxLineLength))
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
            // TODO: Add multiplayer broadcast via Multiplayer.sendChatMessage once verified against Stardew 1.6 DLLs.
            Game1.chatBox.addMessage(message, Color.LightCyan);
        }
    }
}
