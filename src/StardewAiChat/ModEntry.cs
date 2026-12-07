using HarmonyLib;
using StardewAiChat.Services;
using StardewModdingAPI;
using StardewModdingAPI.Events;

namespace StardewAiChat;

/// <summary>
/// Main entry point for the Stardew AI Chat SMAPI mod.
/// </summary>
public sealed class ModEntry : Mod
{
    private ModConfig _config = null!;
    private AiClientService _aiClient = null!;
    private GameContextService _gameContext = null!;
    private ChatService _chatService = null!;

    public override void Entry(IModHelper helper)
    {
        _config = helper.ReadConfig<ModConfig>();
        _aiClient = new AiClientService(_config, Monitor);
        _gameContext = new GameContextService();
        _chatService = new ChatService(_config, _aiClient, _gameContext, Monitor);

        var harmony = new Harmony(ModManifest.UniqueID);
        _chatService.RegisterHarmonyPatches(harmony);

        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        _chatService.FlushPendingMessages();
    }
}
