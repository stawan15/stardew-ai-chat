using HarmonyLib;
using StardewAiChat.Core;
using StardewAiChat.Integrations;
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

        // Persist the repair so the corrected endpoint survives the next launch too.
        if (NormalizeProviderConfig())
            helper.WriteConfig(_config);

        _aiClient = new AiClientService(_config, Monitor, helper.Translation);
        _gameContext = new GameContextService();
        _chatService = new ChatService(_config, _aiClient, _gameContext, helper.Translation, ModManifest, Monitor);

        Monitor.Log($"{ModManifest.Name} v{ModManifest.Version} by {ModManifest.Author} initialized.", LogLevel.Info);

        var harmony = new Harmony(ModManifest.UniqueID);
        _chatService.RegisterHarmonyPatches(harmony);

        helper.Events.GameLoop.GameLaunched += OnGameLaunched;
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
    }

    /// <summary>
    /// Fixes a config where the provider was changed without its endpoint.
    /// </summary>
    /// <returns>Whether any value was corrected.</returns>
    private bool NormalizeProviderConfig()
    {
        var baseUrl = _config.ApiBaseUrl;
        var model = _config.Model;
        ProviderCatalog.Normalize(_config.Provider, ref baseUrl, ref model);

        if (baseUrl == _config.ApiBaseUrl && model == _config.Model)
            return false;

        Monitor.Log($"Provider is {_config.Provider}, so the base URL was corrected from '{_config.ApiBaseUrl}' to '{baseUrl}'.", LogLevel.Warn);
        _config.ApiBaseUrl = baseUrl;
        _config.Model = model;
        return true;
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var configMenu = Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (configMenu is null)
            return;

        configMenu.Register(
            mod: ModManifest,
            reset: () => _config.ResetToDefaults(),
            // GMCM writes back the value each field cached when the menu opened, which can
            // resurrect the old base URL after the provider field already replaced it.
            save: () =>
            {
                NormalizeProviderConfig();
                Helper.WriteConfig(_config);
            }
        );

        configMenu.AddSectionTitle(
            mod: ModManifest,
            text: () => $"{ModManifest.Name} v{ModManifest.Version} by {ModManifest.Author}"
        );

        configMenu.AddTextOption(
            mod: ModManifest,
            name: () => Helper.Translation.Get("gmcm.provider.name"),
            tooltip: () => Helper.Translation.Get("gmcm.provider.tooltip"),
            getValue: () => _config.Provider.ToString(),
            setValue: SetProvider,
            allowedValues: ProviderCatalog.Names
        );

        configMenu.AddTextOption(
            mod: ModManifest,
            name: () => Helper.Translation.Get("gmcm.api-base-url.name"),
            tooltip: () => Helper.Translation.Get("gmcm.api-base-url.tooltip"),
            getValue: () => _config.ApiBaseUrl,
            setValue: value => _config.ApiBaseUrl = value
        );

        configMenu.AddTextOption(
            mod: ModManifest,
            name: () => Helper.Translation.Get("gmcm.api-key.name"),
            tooltip: () => Helper.Translation.Get("gmcm.api-key.tooltip"),
            getValue: () => _config.ApiKey,
            setValue: value => _config.ApiKey = value
        );

        configMenu.AddTextOption(
            mod: ModManifest,
            name: () => Helper.Translation.Get("gmcm.model.name"),
            tooltip: () => Helper.Translation.Get("gmcm.model.tooltip"),
            getValue: () => _config.Model,
            setValue: value => _config.Model = value
        );

        configMenu.AddTextOption(
            mod: ModManifest,
            name: () => Helper.Translation.Get("gmcm.trigger-prefix.name"),
            tooltip: () => Helper.Translation.Get("gmcm.trigger-prefix.tooltip"),
            getValue: () => _config.TriggerPrefix,
            setValue: value => _config.TriggerPrefix = value
        );

        configMenu.AddBoolOption(
            mod: ModManifest,
            name: () => Helper.Translation.Get("gmcm.include-context.name"),
            tooltip: () => Helper.Translation.Get("gmcm.include-context.tooltip"),
            getValue: () => _config.IncludeGameContext,
            setValue: value => _config.IncludeGameContext = value
        );

        configMenu.AddNumberOption(
            mod: ModManifest,
            name: () => Helper.Translation.Get("gmcm.cooldown.name"),
            tooltip: () => Helper.Translation.Get("gmcm.cooldown.tooltip"),
            getValue: () => _config.CooldownSeconds,
            setValue: value => _config.CooldownSeconds = value,
            min: 0,
            max: 60
        );

        configMenu.AddNumberOption(
            mod: ModManifest,
            name: () => Helper.Translation.Get("gmcm.max-line-length.name"),
            tooltip: () => Helper.Translation.Get("gmcm.max-line-length.tooltip"),
            getValue: () => _config.MaxLineLength,
            setValue: value => _config.MaxLineLength = value,
            min: 30,
            max: 120
        );

        configMenu.AddNumberOption(
            mod: ModManifest,
            name: () => Helper.Translation.Get("gmcm.max-history.name"),
            tooltip: () => Helper.Translation.Get("gmcm.max-history.tooltip"),
            getValue: () => _config.MaxHistoryTurns,
            setValue: value => _config.MaxHistoryTurns = value,
            min: 0,
            max: 20
        );

        configMenu.AddNumberOption(
            mod: ModManifest,
            name: () => Helper.Translation.Get("gmcm.cache-ttl.name"),
            tooltip: () => Helper.Translation.Get("gmcm.cache-ttl.tooltip"),
            getValue: () => _config.CacheTtlSeconds,
            setValue: value => _config.CacheTtlSeconds = value,
            min: 0,
            max: 3600
        );
    }

    /// <summary>
    /// Selects a provider and fills in its endpoint and default model so the user
    /// only has to enter the key.
    /// </summary>
    private void SetProvider(string name)
    {
        var provider = ProviderCatalog.Parse(name);
        var (baseUrl, model) = ProviderCatalog.Apply(provider, _config.ApiBaseUrl, _config.Model);

        _config.Provider = provider;
        _config.ApiBaseUrl = baseUrl;
        _config.Model = model;
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        _chatService.FlushPendingMessages();
    }
}
