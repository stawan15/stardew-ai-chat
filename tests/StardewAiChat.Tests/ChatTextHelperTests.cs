using StardewAiChat.Core;
using Xunit;

namespace StardewAiChat.Tests;

public class ChatTextHelperTests
{
    [Theory]
    [InlineData("!ai what gifts does Abigail love?", "!ai", "what gifts does Abigail love?")]
    [InlineData("!AI   hello  ", "!ai", "hello")]
    [InlineData("hello world", "!ai", null)]
    [InlineData("!ai   ", "!ai", null)]
    [InlineData("", "!ai", null)]
    public void ExtractQuestion_ReturnsExpectedResult(string input, string prefix, string? expected)
    {
        var result = ChatTextHelper.ExtractQuestion(input, prefix);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("next", true)]
    [InlineData("NEXT", true)]
    [InlineData("todo", true)]
    [InlineData("next day", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsNextCommand_DetectsCommand(string? input, bool expected)
    {
        Assert.Equal(expected, ChatTextHelper.IsNextCommand(input));
    }

    [Fact]
    public void WrapText_SplitsLongTextIntoLinesWithinLimit()
    {
        var text = "Abigail loves Amethyst, Pumpkin, and Spicy Eel in Stardew Valley.";
        var lines = ChatTextHelper.WrapText(text, 25);

        Assert.True(lines.Count > 1);
        Assert.All(lines, line => Assert.True(line.Length <= 25));
    }

    [Fact]
    public void WrapText_SplitsLongUnspacedTextSuchAsThai()
    {
        var thaiText = "อะบิเกลชอบแร่อเมทิสต์ฟักทองและช็อกโกแลตเค้กมากที่สุดในเกมสตา์ดิวแวลลีย์";
        var lines = ChatTextHelper.WrapText(thaiText, 20);

        Assert.True(lines.Count > 1);
        Assert.All(lines, line => Assert.True(line.Length <= 20));
    }

    [Fact]
    public void WrapText_SplitsExplicitNewlines()
    {
        var text = "Line one\nLine two";
        var lines = ChatTextHelper.WrapText(text, 50);

        Assert.Equal(new[] { "Line one", "Line two" }, lines);
    }

    [Fact]
    public void WrapText_ReturnsEmptyForWhitespace()
    {
        var lines = ChatTextHelper.WrapText("   ", 50);
        Assert.Empty(lines);
    }

    [Fact]
    public void BuildSystemPrompt_IncludesGameContextWhenProvided()
    {
        var prompt = ChatTextHelper.BuildSystemPrompt("Year 1, spring 5, Weather: Sunny");
        Assert.Contains("Current game state: Year 1, spring 5, Weather: Sunny", prompt);
    }

    [Fact]
    public void BuildSystemPrompt_OmitsGameContextWhenNull()
    {
        var prompt = ChatTextHelper.BuildSystemPrompt(null);
        Assert.DoesNotContain("Current game state:", prompt);
    }

    [Theory]
    [InlineData("clear", true)]
    [InlineData("  RESET ", true)]
    [InlineData("clear history", false)]
    [InlineData("", false)]
    public void IsClearCommand_DetectsClearAndReset(string input, bool expected)
    {
        Assert.Equal(expected, ChatTextHelper.IsClearCommand(input));
    }

    [Theory]
    [InlineData("about", true)]
    [InlineData("  CREDITS ", true)]
    [InlineData("about abigail", false)]
    [InlineData("", false)]
    public void IsAboutCommand_DetectsAboutAndCredits(string input, bool expected)
    {
        Assert.Equal(expected, ChatTextHelper.IsAboutCommand(input));
    }
}
