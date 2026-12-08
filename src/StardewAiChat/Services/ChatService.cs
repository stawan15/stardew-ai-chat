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
    private readonly ITranslationHelper _translation;
    private readonly IManifest _manifest;
    private readonly IMonitor _monitor;
    private readonly ConcurrentQueue<string> _pendingMessages = new();

    private DateTime _lastRequestUtc = DateTime.MinValue;

    public ChatService(
        ModConfig config,
        AiClientService aiClient,
        GameContextService gameContext,
        ITranslationHelper translation,
        IManifest manifest,
        IMonitor monitor)
    {
        _config = config;
        _aiClient = aiClient;
        _gameContext = gameContext;
        _translation = translation;
        _manifest = manifest;
        _monitor = monitor;
        _instance = this;
    }

    public void RegisterHarmonyPatches(Harmony harmony)
    {
        // Stardew 1.6 has two ChatBox.textBoxEnter overloads, so the parameter types
        // must be given explicitly or Harmony throws AmbiguousMatchException.
        var target = AccessTools.Method(typeof(ChatBox), nameof(ChatBox.textBoxEnter), new[] { typeof(string) });
        if (target is null)
        {
            _monitor.Log("Could not find ChatBox.textBoxEnter(string); AI chat is disabled.", LogLevel.Error);
            return;
        }

        var prefix = AccessTools.Method(typeof(ChatService), nameof(OnTextBoxEnterPrefix));
        harmony.Patch(target, prefix: new HarmonyMethod(prefix));
    }

    /// <summary>
    /// Returns false to swallow the message so trigger commands stay out of the normal chat log.
    /// </summary>
    private static bool OnTextBoxEnterPrefix(string __0)
    {
        return _instance?.HandleSubmittedText(__0) != true;
    }

    /// <summary>Handles a submitted chat line; returns true when the mod consumed it.</summary>
    private bool HandleSubmittedText(string? rawText)
    {
        var question = ChatTextHelper.ExtractQuestion(rawText, _config.TriggerPrefix);
        if (question is null)
            return false;

        if (ChatTextHelper.IsClearCommand(question))
        {
            _aiClient.ClearMemory();
            _pendingMessages.Enqueue(_translation.Get("chat.cleared"));
            return true;
        }

        if (ChatTextHelper.IsAboutCommand(question))
        {
            _pendingMessages.Enqueue($"[AI] {_manifest.Name} v{_manifest.Version} by {_manifest.Author}");
            return true;
        }

        var now = DateTime.UtcNow;
        if ((now - _lastRequestUtc).TotalSeconds < _config.CooldownSeconds)
        {
            _pendingMessages.Enqueue(_translation.Get("chat.cooldown"));
            return true;
        }

        _lastRequestUtc = now;
        _pendingMessages.Enqueue(_translation.Get("chat.thinking"));

        // "next"/"todo" expands the short command into an actionable question.
        var isNext = ChatTextHelper.IsNextCommand(question);
        var effectiveQuestion = isNext
            ? _translation.Get("chat.next-question")
            : question;

        var contextSummary = _config.IncludeGameContext || isNext
            ? _gameContext.GetCurrentContextSummary()
            : null;

        // Only stable details go into the cache key, otherwise every message misses.
        // A "what should I do next" answer depends on volatile state, so never cache it.
        var cacheSignature = isNext ? null : _gameContext.GetCacheSignature();

        _ = Task.Run(async () =>
        {
            var answer = await _aiClient.AskAsync(effectiveQuestion, contextSummary, cacheSignature);
            foreach (var line in ChatTextHelper.WrapText(answer, _config.MaxLineLength))
            {
                _pendingMessages.Enqueue($"[AI] {line}");
            }
        });

        return true;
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
