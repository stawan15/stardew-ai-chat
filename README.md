# Stardew AI Chat

An in-game AI assistant mod for **Stardew Valley (1.6+)** built with **SMAPI**, supporting both **Windows** and **macOS**.  
Ask questions about Stardew Valley directly in the in-game chat box (e.g., `!ai what gifts does Abigail love?`) using **OpenCode API** or any **OpenAI-compatible LLM API**.

## Features (Planned)
- **Cross-Platform:** Single `.NET 6` SMAPI mod for Windows and macOS (Intel & Apple Silicon).
- **Flexible LLM Backend:** Works with OpenCode API, OpenAI, OpenRouter, Gemini (OpenAI-compat), or local Ollama.
- **Game-Aware Context:** Automatically includes current season, day, year, weather, and player location in the prompt.
- **Non-Blocking Async:** HTTP calls run off the main game thread so gameplay never freezes.
- **Multiplayer Safe:** Configurable local-only output or multiplayer broadcast, with cooldown protection.

## Project Structure

```text
stardew-ai-chat/
├── .github/workflows/       # CI workflows
├── docs/                    # Architecture & design notes
├── src/
│   └── StardewAiChat/       # Main SMAPI mod source
│       ├── Integrations/    # Optional mod integrations (GMCM)
│       ├── Services/        # AI client, ChatBox handler, Game context
│       ├── ModConfig.cs
│       ├── ModEntry.cs
│       ├── StardewAiChat.csproj
│       └── manifest.json
├── .gitignore
├── LICENSE
└── README.md
```

## Prerequisites (for Building)
- [.NET 6.0 SDK](https://dotnet.microsoft.com/download/dotnet/6.0) (or newer)
- [Stardew Valley 1.6+](https://www.stardewvalley.net/)
- [SMAPI 4.0+](https://smapi.io/)

## Build Instructions (Windows & macOS)

```bash
cd src/StardewAiChat
dotnet build
```

`Pathoschild.Stardew.ModBuildConfig` automatically detects your Stardew Valley installation path on both Windows and macOS and copies the compiled mod into your `Mods/` folder.

## Configuration

After running the game once with the mod installed, edit `config.json` in `Mods/StardewAiChat/`:

```json
{
  "ApiBaseUrl": "https://api.openai.com/v1",
  "ApiKey": "YOUR_API_KEY",
  "Model": "gpt-4o-mini",
  "TriggerPrefix": "!ai",
  "IncludeGameContext": true,
  "BroadcastInMultiplayer": false,
  "CooldownSeconds": 3
}
```
