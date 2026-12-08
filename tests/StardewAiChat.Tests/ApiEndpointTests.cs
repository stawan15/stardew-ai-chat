using StardewAiChat.Core;
using Xunit;

namespace StardewAiChat.Tests;

public class ApiEndpointTests
{
    [Theory]
    [InlineData("https://api.openai.com/v1", "https://api.openai.com/v1/chat/completions")]
    [InlineData("https://api.openai.com/v1/", "https://api.openai.com/v1/chat/completions")]
    [InlineData("http://localhost:11434/v1", "http://localhost:11434/v1/chat/completions")]
    [InlineData("https://proxy.example.com/chat/completions", "https://proxy.example.com/chat/completions")]
    public void TryBuild_AppendsCompletionsPath(string baseUrl, string expected)
    {
        Assert.True(ApiEndpoint.TryBuild(baseUrl, out var url));
        Assert.Equal(expected, url);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("api.openai.com/v1")]
    [InlineData("ftp://example.com/v1")]
    public void TryBuild_RejectsInvalidBaseUrl(string? baseUrl)
    {
        Assert.False(ApiEndpoint.TryBuild(baseUrl, out _));
    }
}
