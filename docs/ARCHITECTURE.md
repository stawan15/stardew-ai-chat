# Architecture Notes

## Overview
`StardewAiChat` is a `.NET 6` SMAPI mod designed to run identically on **Windows** and **macOS**.

## Threading Model
- **Game Thread:** SMAPI `ModEntry` + Harmony `ChatBox.textBoxEnter` postfix + `UpdateTicked` event.
- **Background Task:** `AiClientService.AskAsync` executes HTTP requests asynchronously via `HttpClient` so the game never stutters or freezes.
- **Thread-Safe Handoff:** Responses are pushed to a `ConcurrentQueue<string>` and flushed to `Game1.chatBox` on `UpdateTicked`.

## Cross-Platform Guidelines
- Do not reference Windows-only assemblies (`System.Windows.Forms`, Win32 P/Invoke).
- Always use `Path.Combine` for file paths.
- Keep `Pathoschild.Stardew.ModBuildConfig` updated for SMAPI 4.x / Stardew Valley 1.6+.
