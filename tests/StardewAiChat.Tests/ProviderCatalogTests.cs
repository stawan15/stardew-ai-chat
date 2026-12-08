using StardewAiChat.Core;
using Xunit;

namespace StardewAiChat.Tests;

public class ProviderCatalogTests
{
    [Fact]
    public void All_KnownProviders_AreInNames()
    {
        foreach (var info in ProviderCatalog.All)
            Assert.Contains(info.Provider.ToString(), ProviderCatalog.Names);
    }

    [Fact]
    public void Get_ReturnsEndpointForEachKnownProvider()
    {
        Assert.Equal("https://api.openai.com/v1", ProviderCatalog.Get(AiProvider.OpenAI).BaseUrl);
        Assert.Equal("https://openrouter.ai/api/v1", ProviderCatalog.Get(AiProvider.OpenRouter).BaseUrl);
        Assert.Equal("http://localhost:11434/v1", ProviderCatalog.Get(AiProvider.Ollama).BaseUrl);
        Assert.StartsWith("https://generativelanguage.googleapis.com", ProviderCatalog.Get(AiProvider.Gemini).BaseUrl);
        Assert.Equal("https://opencode.ai/inference/openai/v1", ProviderCatalog.Get(AiProvider.OpenCode).BaseUrl);
        Assert.Equal("https://opencode.ai/inference/go/openai/v1", ProviderCatalog.Get(AiProvider.OpenCodeGo).BaseUrl);
        Assert.Equal("deepseek-v4.1-flash", ProviderCatalog.Get(AiProvider.OpenCodeGo).DefaultModel);
    }

    [Theory]
    [InlineData("OpenAI", AiProvider.OpenAI)]
    [InlineData("openrouter", AiProvider.OpenRouter)]
    [InlineData("OLLAMA", AiProvider.Ollama)]
    [InlineData("Gemini", AiProvider.Gemini)]
    [InlineData("OpenCode", AiProvider.OpenCode)]
    [InlineData("OpenCodeGo", AiProvider.OpenCodeGo)]
    [InlineData("Custom", AiProvider.Custom)]
    [InlineData("nonsense", AiProvider.OpenAI)]
    [InlineData(null, AiProvider.OpenAI)]
    public void Parse_FallsBackToOpenAI(string? input, AiProvider expected)
    {
        Assert.Equal(expected, ProviderCatalog.Parse(input));
    }

    [Fact]
    public void Apply_FillsDefaultsForKnownProvider()
    {
        var (baseUrl, model) = ProviderCatalog.Apply(AiProvider.Ollama, "https://api.openai.com/v1", "gpt-4o-mini");

        Assert.Equal("http://localhost:11434/v1", baseUrl);
        Assert.Equal("llama3.1", model);
    }

    [Fact]
    public void OnlyOpenCodeGo_RequiresSessionId()
    {
        foreach (var info in ProviderCatalog.All)
            Assert.Equal(info.Provider == AiProvider.OpenCodeGo, info.RequiresSessionId);
    }

    [Fact]
    public void Normalize_ReplacesBaseUrlLeftFromAnotherProvider()
    {
        // Reproduces the GMCM save that resurrected the OpenAI endpoint for OpenCodeGo.
        var baseUrl = "https://api.openai.com/v1";
        var model = "gpt-4o-mini";

        ProviderCatalog.Normalize(AiProvider.OpenCodeGo, ref baseUrl, ref model);

        Assert.Equal("https://opencode.ai/inference/go/openai/v1", baseUrl);
        Assert.Equal("deepseek-v4.1-flash", model);
    }

    [Fact]
    public void Normalize_ReplacesZenUrlWhenSwitchingToGo()
    {
        // Both live on opencode.ai, so only a full-URL comparison catches this.
        var baseUrl = "https://opencode.ai/inference/openai/v1";
        var model = "deepseek-v4.1-flash";

        ProviderCatalog.Normalize(AiProvider.OpenCodeGo, ref baseUrl, ref model);

        Assert.Equal("https://opencode.ai/inference/go/openai/v1", baseUrl);
    }

    [Fact]
    public void Normalize_KeepsUserProxyUrl()
    {
        var baseUrl = "https://my-proxy.example.com/v1";
        var model = "my-model";

        ProviderCatalog.Normalize(AiProvider.OpenCodeGo, ref baseUrl, ref model);

        Assert.Equal("https://my-proxy.example.com/v1", baseUrl);
        Assert.Equal("my-model", model);
    }

    [Fact]
    public void Normalize_KeepsBaseUrlAlreadyMatchingProvider()
    {
        var baseUrl = "https://opencode.ai/inference/go/openai/v1/";
        var model = "deepseek-v4-pro";

        ProviderCatalog.Normalize(AiProvider.OpenCodeGo, ref baseUrl, ref model);

        Assert.Equal("https://opencode.ai/inference/go/openai/v1/", baseUrl);
        Assert.Equal("deepseek-v4-pro", model);
    }

    [Fact]
    public void Normalize_DoesNotTouchCustomProvider()
    {
        var baseUrl = "https://my-proxy/v1";
        var model = "my-model";

        ProviderCatalog.Normalize(AiProvider.Custom, ref baseUrl, ref model);

        Assert.Equal("https://my-proxy/v1", baseUrl);
        Assert.Equal("my-model", model);
    }

    [Fact]
    public void Apply_KeepsUserValuesForCustom()
    {
        var (baseUrl, model) = ProviderCatalog.Apply(AiProvider.Custom, "https://my-proxy/v1", "my-model");

        Assert.Equal("https://my-proxy/v1", baseUrl);
        Assert.Equal("my-model", model);
    }
}
