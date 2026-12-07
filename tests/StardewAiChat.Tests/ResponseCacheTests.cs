using StardewAiChat.Core;
using Xunit;

namespace StardewAiChat.Tests;

public class ResponseCacheTests
{
    [Fact]
    public void TryGet_ReturnsCachedValueBeforeExpiration()
    {
        var now = new DateTimeOffset(2026, 12, 8, 0, 0, 0, TimeSpan.Zero);
        var cache = new ResponseCache(() => now);
        var key = ResponseCache.BuildKey("What does Abigail love?", "spring 1");

        cache.Set(key, "Amethyst and Pumpkin", TimeSpan.FromMinutes(5));

        var hit = cache.TryGet(key, out var value);
        Assert.True(hit);
        Assert.Equal("Amethyst and Pumpkin", value);
    }

    [Fact]
    public void TryGet_ExpiresAfterTtl()
    {
        var now = new DateTimeOffset(2026, 12, 8, 0, 0, 0, TimeSpan.Zero);
        var cache = new ResponseCache(() => now);
        var key = ResponseCache.BuildKey("test", null);

        cache.Set(key, "cached", TimeSpan.FromSeconds(10));
        now = now.AddSeconds(11);

        var hit = cache.TryGet(key, out var value);
        Assert.False(hit);
        Assert.Equal("", value);
    }

    [Fact]
    public void BuildKey_NormalizesCaseAndWhitespace()
    {
        var k1 = ResponseCache.BuildKey("  Hello World ", "Spring 1");
        var k2 = ResponseCache.BuildKey("hello world", "  spring 1 ");

        Assert.Equal(k1, k2);
    }
}
