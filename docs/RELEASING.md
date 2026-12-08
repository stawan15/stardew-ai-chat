# Releasing

The mod cannot be compiled in GitHub-hosted CI: `Pathoschild.Stardew.ModBuildConfig` reads
`Stardew Valley.dll`, `StardewModdingAPI.dll` and friends from a real game install, and those
assemblies are proprietary, so no NuGet package provides them. CI therefore builds and tests
`StardewAiChat.Core` only.

`Release` (`.github/workflows/release.yml`) runs on a `v*` tag, repeats the tests, checks that the
tag matches `manifest.json`, and creates the GitHub release. The mod zip is built locally and
attached to that release.

## Steps

1. Bump `Version` in `src/StardewAiChat/StardewAiChat.csproj` and `src/StardewAiChat/manifest.json`
   to the same value.
2. Build the release zip (requires Stardew Valley 1.6+ and SMAPI installed):

   ```bash
   dotnet test tests/StardewAiChat.Tests -c Release
   dotnet build src/StardewAiChat/StardewAiChat.csproj -c Release
   ```

   The zip lands in `src/StardewAiChat/bin/Release/net6.0/StardewAiChat <version>.zip`.

3. Commit, tag, and push:

   ```bash
   git tag v0.1.0
   git push origin main --tags
   ```

4. Wait for the `Release` workflow, then attach the zip:

   ```bash
   gh release upload v0.1.0 "src/StardewAiChat/bin/Release/net6.0/StardewAiChat 0.1.0.zip"
   ```
