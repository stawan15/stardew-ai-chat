using StardewAiChat.Core;
using Xunit;

namespace StardewAiChat.Tests;

public class ApiKeyValidatorTests
{
    [Theory]
    [InlineData(AiProvider.OpenAI, "sk-proj-abc123", ApiKeyIssue.None)]
    [InlineData(AiProvider.OpenAI, "sk-or-v1-abc123", ApiKeyIssue.InvalidFormat)]
    [InlineData(AiProvider.OpenAI, "AIzaSyABC", ApiKeyIssue.InvalidFormat)]
    [InlineData(AiProvider.OpenAI, "", ApiKeyIssue.Missing)]
    [InlineData(AiProvider.OpenAI, "   ", ApiKeyIssue.Missing)]
    [InlineData(AiProvider.OpenAI, "YOUR_API_KEY_HERE", ApiKeyIssue.InvalidFormat)]
    [InlineData(AiProvider.OpenRouter, "sk-or-v1-abc123", ApiKeyIssue.None)]
    [InlineData(AiProvider.OpenRouter, "sk-proj-abc123", ApiKeyIssue.InvalidFormat)]
    [InlineData(AiProvider.Gemini, "AIzaSyABC", ApiKeyIssue.None)]
    [InlineData(AiProvider.Gemini, "sk-proj-abc123", ApiKeyIssue.InvalidFormat)]
    [InlineData(AiProvider.OpenCode, "oc_sk_1a2b3c4d5e6f_xyz", ApiKeyIssue.None)]
    [InlineData(AiProvider.OpenCodeGo, "oc_sk_1a2b3c4d5e6f_xyz", ApiKeyIssue.None)]
    [InlineData(AiProvider.OpenCodeGo, "sk-proj-abc123", ApiKeyIssue.InvalidFormat)]
    [InlineData(AiProvider.OpenCode, "", ApiKeyIssue.Missing)]
    [InlineData(AiProvider.Ollama, "", ApiKeyIssue.None)]
    [InlineData(AiProvider.Custom, "any-long-enough-key", ApiKeyIssue.None)]
    [InlineData(AiProvider.Custom, "short", ApiKeyIssue.InvalidFormat)]
    public void Validate_ReturnsExpectedIssue(AiProvider provider, string key, ApiKeyIssue expected)
    {
        Assert.Equal(expected, ApiKeyValidator.Validate(provider, key).Issue);
    }

    [Fact]
    public void Validate_PointsOutMismatchedProvider()
    {
        var check = ApiKeyValidator.Validate(AiProvider.OpenAI, "sk-or-v1-abc123");

        Assert.Contains("OpenRouter", check.Detail);
    }

    [Fact]
    public void Validate_AcceptsOpenCodeKeyForEitherEndpoint()
    {
        Assert.Equal(ApiKeyIssue.None, ApiKeyValidator.Validate(AiProvider.OpenCodeGo, "oc_sk_abc123456").Issue);
        Assert.Equal(ApiKeyIssue.None, ApiKeyValidator.Validate(AiProvider.OpenCode, "oc_sk_abc123456").Issue);
    }
}
