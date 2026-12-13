> **Read-only mirror:** Development happens on [GitLab](https://gitlab.com/sutipojr/stardew-ai-chat). This GitHub repository is mirrored automatically; please open issues and merge requests on GitLab.

# Stardew AI Chat

[![CI](https://gitlab.com/sutipojr/stardew-ai-chat/badges/main/pipeline.svg)](https://gitlab.com/sutipojr/stardew-ai-chat/-/pipelines)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
![SMAPI](https://img.shields.io/badge/SMAPI-4.0%2B-blue)
![Platform](https://img.shields.io/badge/Platform-Windows%20%7C%20macOS-lightgrey)

An open-source, cross-platform AI assistant mod for **Stardew Valley (1.6+)** built with **SMAPI**.  
Ask questions about the game directly inside the in-game chat box (e.g., `!ai what gifts does Abigail love?`) using **OpenCode**, **OpenAI**, **OpenRouter**, **Ollama (local/free)**, or any **OpenAI-compatible API**.

---

## Features

- **Cross-Platform (Windows & macOS):** Built on `.NET 6` + SMAPI 4.x with zero Windows-only dependencies. Works on Windows, Intel Mac, and Apple Silicon Mac.
- **Provider-Agnostic LLM Backend:** Supports any `/v1/chat/completions` endpoint (OpenCode, OpenAI, OpenRouter, Gemini OpenAI-compat, or local Ollama).
- **Live Game Context:** Automatically attaches your current **Year, Season, Day, Weather, and Location** to the prompt so you can ask context-aware questions like `!ai what fish can I catch right now?`.
- **Non-Blocking Async Execution:** API requests run off the main game thread (`Task.Run` + `ConcurrentQueue`), so your game never stutters or freezes.
- **Chat-Friendly Output:** Automatically wraps long replies to fit the Stardew Valley chat box and enforces cooldowns to prevent spam.

---

## Architecture Flow

```mermaid
flowchart TD
    A["Player types '!ai question' in ChatBox"] --> B["Harmony Prefix: ChatBox.textBoxEnter"]
    B --> C{"Matches TriggerPrefix & Cooldown OK?"}
    C -- No --> D["Ignore or show cooldown notice"]
    C -- Yes --> E["GameContextService: Read Season, Day, Weather, Location"]
    E --> F["Enqueue '[AI] Thinking...'"]
    F --> G["Background Task: AiClientService.AskAsync"]
    G --> H["HTTP POST /v1/chat/completions (OpenCode / OpenAI / Ollama)"]
    H --> I["ChatTextHelper.WrapText"]
    I --> J["ConcurrentQueue"]
    J --> K["SMAPI UpdateTicked (Main Thread)"]
    K --> L["Game1.chatBox.addMessage"]
```

```mermaid
sequenceDiagram
    participant Player
    participant GameThread as "Game Thread (SMAPI / Harmony)"
    participant Worker as "Background Task (HttpClient)"
    participant LLM as "LLM API (OpenCode / OpenAI / Ollama)"

    Player->>GameThread: Types "!ai what gifts does Abigail love?"
    GameThread->>GameThread: Check prefix, cooldown & read live game state
    GameThread-->>Player: "[AI] Thinking..."
    GameThread->>Worker: Task.Run(AskAsync)
    Worker->>LLM: POST /chat/completions (system prompt + context + question)
    LLM-->>Worker: JSON response
    Worker->>GameThread: Enqueue wrapped lines into ConcurrentQueue
    GameThread-->>Player: Flush lines to ChatBox on UpdateTicked
```

---

## Requirements

### For Players / Testing in Game
- **Stardew Valley** `1.6+`
- **SMAPI** `4.0+` ([smapi.io](https://smapi.io))
- *(Optional)* **Thai Font / Thai Localization Mod** if you want Thai characters and tone marks to render properly in the in-game chat box.

### For Developers (Building from Source)
- **.NET SDK** `6.0+` (`.NET 8.0` / `10.0` SDKs also build `net6.0` cleanly)
- **Git**

---

## Installation & Build (Windows & macOS)

### 1. Clone the repository
```bash
git clone https://gitlab.com/sutipojr/stardew-ai-chat.git
cd stardew-ai-chat
```

### 2. Build & Auto-Deploy Mod
```bash
cd src/StardewAiChat
dotnet build
```
`Pathoschild.Stardew.ModBuildConfig` automatically detects your Stardew Valley installation on Windows or macOS and copies the compiled mod into your `Mods/StardewAiChat/` directory.

> **Custom game location?** Pass `-p:GamePath`:
> - **macOS:** `dotnet build -p:GamePath="/Applications/Stardew Valley.app/Contents/MacOS"`
> - **Windows:** `dotnet build -p:GamePath="C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley"`

For a step-by-step macOS checklist, see [docs/MACOS_SETUP.md](docs/MACOS_SETUP.md).

---

## Configuration

Copy [`src/StardewAiChat/config.example.json`](src/StardewAiChat/config.example.json) to `Mods/StardewAiChat/config.json` (or launch the game once to let SMAPI generate `config.json`), then edit it:

| Key | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `Provider` | `string` | `OpenAI` | `OpenAI`, `OpenRouter`, `Ollama`, `Gemini`, `OpenCode`, `OpenCodeGo`, or `Custom`. Selecting one in GMCM fills in its base URL and default model. |
| `ApiBaseUrl` | `string` | `https://api.openai.com/v1` | Base URL for any OpenAI-compatible `/chat/completions` endpoint. |
| `ApiKey` | `string` | `""` | Bearer API key for your provider (never commit this file). |
| `Model` | `string` | `gpt-4o-mini` | Model ID to request from the API. |
| `TriggerPrefix` | `string` | `!ai` | Chat prefix that triggers the AI assistant (case-insensitive). |
| `IncludeGameContext` | `bool` | `true` | Attach live state (date, weather, time, money, stamina, skills, quests, friendships, inventory) to the prompt. |
| `CooldownSeconds` | `int` | `3` | Minimum seconds between requests to prevent accidental spam. |
| `MaxLineLength` | `int` | `60` | Maximum characters per wrapped line in the chat box. |

### Provider Examples

<details>
<summary><strong>OpenAI</strong></summary>

```json
{
  "Provider": "OpenAI",
  "ApiBaseUrl": "https://api.openai.com/v1",
  "ApiKey": "sk-...",
  "Model": "gpt-4o-mini"
}
```
</details>

<details>
<summary><strong>OpenRouter</strong></summary>

```json
{
  "Provider": "OpenRouter",
  "ApiBaseUrl": "https://openrouter.ai/api/v1",
  "ApiKey": "sk-or-...",
  "Model": "google/gemini-2.0-flash-001"
}
```
</details>

<details>
<summary><strong>Local Ollama (Free / Offline)</strong></summary>

1. Install [Ollama](https://ollama.com) and run `ollama run llama3.1`.
2. Set `config.json`:
```json
{
  "Provider": "Ollama",
  "ApiBaseUrl": "http://localhost:11434/v1",
  "ApiKey": "ollama",
  "Model": "llama3.1"
}
```
</details>

<details>
<summary><strong>OpenCode Zen (pay-as-you-go)</strong></summary>

```json
{
  "Provider": "OpenCode",
  "ApiBaseUrl": "https://opencode.ai/inference/openai/v1",
  "ApiKey": "oc_sk_1a2b3c4d5e6f_...",
  "Model": "deepseek-v4.1-flash"
}
```
</details>

<details>
<summary><strong>OpenCode Go (flat-rate subscription)</strong></summary>

Same key, different base URL. Go also needs a stable session header, which the mod sends
automatically (`x-opencode-session`), plus its own user agent as OpenCode requires.

```json
{
  "Provider": "OpenCodeGo",
  "ApiBaseUrl": "https://opencode.ai/inference/go/openai/v1",
  "ApiKey": "oc_sk_1a2b3c4d5e6f_...",
  "Model": "deepseek-v4.1-flash"
}
```
</details>

<details>
<summary><strong>Custom OpenAI-Compatible Endpoint</strong></summary>

```json
{
  "Provider": "Custom",
  "ApiBaseUrl": "https://your-proxy-endpoint/v1",
  "ApiKey": "your-api-key",
  "Model": "your-model-name"
}
```
</details>

---

## In-Game Usage

1. Launch Stardew Valley through SMAPI and load a save.
2. Press **`T`** (default chat key) to open the chat box.
3. Type your question starting with `!ai`:
   - `!ai what gifts does Abigail love?`
   - `!ai what fish can I catch here today?`
   - `!ai how do I unlock the Greenhouse?`
   - `!ai next` — reads your save (quests, money, stamina, skills, friendships, inventory) and suggests what to do today
4. You will see `[AI] Thinking...` followed by a concise response wrapped to fit the chat window.

### Live Game Context

With `IncludeGameContext` on, every prompt carries the current date, weather, time, location, money,
stamina, mine depth, skills, up to 5 active quests, your 3 closest friendships, and 8 held items.
`!ai next` always sends this context, even when the option is off.

---

## Project Structure

```text
stardew-ai-chat/
├── .github/
│   ├── ISSUE_TEMPLATE/         # Bug report & feature request templates
│   ├── workflows/              # GitHub Actions CI (Linux/Win/macOS) & Release CD
│   └── PULL_REQUEST_TEMPLATE.md
├── docs/
│   ├── ARCHITECTURE.md         # Threading & cross-platform design notes
│   ├── MACOS_SETUP.md          # macOS build & test checklist
│   └── RELEASING.md            # How to build and publish a release
├── src/
│   ├── StardewAiChat/          # SMAPI mod project (Harmony + Game API)
│   │   ├── Integrations/       # Generic Mod Config Menu (GMCM) interface
│   │   ├── Services/           # AiClientService, ChatService, GameContextService
│   │   ├── ModConfig.cs
│   │   ├── ModEntry.cs
│   │   ├── StardewAiChat.csproj
│   │   ├── config.example.json
│   │   └── manifest.json
│   └── StardewAiChat.Core/     # Pure .NET 6 logic (testable without game DLLs)
├── tests/
│   └── StardewAiChat.Tests/    # xUnit test suite
├── CODE_OF_CONDUCT.md
├── CONTRIBUTING.md
├── LICENSE
└── README.md
```

---

## Running Tests

Unit tests cover `StardewAiChat.Core` and run on Linux, Windows, and macOS without requiring Stardew Valley game files:

```bash
dotnet test tests/StardewAiChat.Tests/StardewAiChat.Tests.csproj
```

---

## Contributing

Contributions are welcome! Please read [CONTRIBUTING.md](CONTRIBUTING.md) and [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md) before opening a pull request.

## License

This project is licensed under the [MIT License](LICENSE).
