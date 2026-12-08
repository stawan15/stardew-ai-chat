using StardewAiChat.Core;
using Xunit;

namespace StardewAiChat.Tests;

public class AiResponseParserTests
{
    [Fact]
    public void Parse_ReturnsContent_WhenReplyIsPresent()
    {
        const string body = """
            {"choices":[{"index":0,"finish_reason":"stop","message":{"role":"assistant","content":"Robin loves Spaghetti."}}]}
            """;

        var result = AiResponseParser.Parse(body);

        Assert.Equal(AiResponseIssue.None, result.Issue);
        Assert.Equal("Robin loves Spaghetti.", result.Content);
    }

    [Fact]
    public void Parse_ReportsTruncated_WhenReasoningAteTheTokenBudget()
    {
        // Reproduced with deepseek-v4.1-flash at max_tokens=250.
        const string body = """
            {"choices":[{"index":0,"finish_reason":"length","message":{"role":"assistant","content":"","reasoning_content":"We need answer one word."}}]}
            """;

        var result = AiResponseParser.Parse(body);

        Assert.Equal(AiResponseIssue.Truncated, result.Issue);
        Assert.Null(result.Content);
    }

    [Fact]
    public void Parse_ReportsEmpty_WhenModelReturnedNoText()
    {
        const string body = """
            {"choices":[{"index":0,"finish_reason":"stop","message":{"role":"assistant","content":"   "}}]}
            """;

        Assert.Equal(AiResponseIssue.Empty, AiResponseParser.Parse(body).Issue);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("""{"choices":[]}""")]
    [InlineData("""{"choices":[{"message":"hi"}]}""")]
    public void Parse_ReportsMalformed_ForUnusableBodies(string body)
    {
        Assert.Equal(AiResponseIssue.Malformed, AiResponseParser.Parse(body).Issue);
    }
}
