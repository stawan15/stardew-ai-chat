# Contributing to Stardew AI Chat

Thank you for your interest in contributing!

## Development Setup
1. Install **.NET SDK 6.0+** (or 8.0/10.0+).
2. Clone the repository:
   ```bash
   git clone https://github.com/stawan15/stardew-ai-chat.git
   cd stardew-ai-chat
   ```
3. Run unit tests (no Stardew Valley installation required):
   ```bash
   dotnet test tests/StardewAiChat.Tests/StardewAiChat.Tests.csproj
   ```
4. To build the full SMAPI mod (requires Stardew Valley 1.6+ & SMAPI):
   ```bash
   cd src/StardewAiChat
   dotnet build
   ```

## Guidelines
- Keep `StardewAiChat` **100% cross-platform** (Windows & macOS). Do not introduce Windows-only APIs.
- Put pure, testable logic in `StardewAiChat.Core` and add unit tests in `StardewAiChat.Tests`.
- Never commit `config.json`, API keys, or secrets.
- Follow existing C# formatting and add concise XML docstrings for public APIs.
