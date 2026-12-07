# macOS Setup & Test Guide

## 1. Prerequisites on macOS
1. **Stardew Valley (1.6+)** installed (Steam or GOG).
2. **SMAPI (4.0+)** installed:
   - Download from [smapi.io](https://smapi.io)
   - Unzip and run `install on macOS.command`
3. **.NET SDK (6.0 or 8.0+):**
   ```bash
   brew install dotnet-sdk
   dotnet --version
   ```

## 2. Clone & Build
```bash
git clone https://github.com/stawan15/stardew-ai-chat.git
cd stardew-ai-chat/src/StardewAiChat
dotnet build
```
`Pathoschild.Stardew.ModBuildConfig` will automatically detect your Stardew Valley install on macOS and copy the built mod into `Mods/StardewAiChat/`.

> If Stardew Valley is in a custom folder, pass `-p:GamePath="/path/to/Stardew Valley/Contents/MacOS"`.

## 3. Configure API Key
Copy `config.example.json` to your game's `Mods/StardewAiChat/config.json` (or launch the game once to generate it) and set your API key:
- **OpenAI / OpenRouter / OpenCode:** Set `ApiBaseUrl`, `ApiKey`, and `Model`.
- **Local Ollama (free):** Set `ApiBaseUrl` to `http://localhost:11434/v1`, `ApiKey` to `ollama`, and `Model` to your pulled model (e.g. `llama3.1`).

## 4. In-Game Test Checklist
1. Launch Stardew Valley via SMAPI (Steam should launch SMAPI automatically after install).
2. Check the SMAPI terminal window for `Loaded Stardew AI Chat`.
3. Load a save, press **`T`** (or chat key), and type:
   - `!ai what gifts does Abigail love?`
   - `!ai what fish can I catch right now?`
4. Verify `[AI] Thinking...` appears followed by the answer without freezing the game.
