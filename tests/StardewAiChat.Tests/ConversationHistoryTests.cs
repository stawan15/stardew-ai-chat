using StardewAiChat.Core;
using Xunit;

namespace StardewAiChat.Tests;

public class ConversationHistoryTests
{
    [Fact]
    public void AddTurn_RespectsMaxTurnsLimit()
    {
        var history = new ConversationHistory(maxTurns: 2);

        history.AddTurn("Q1", "A1");
        history.AddTurn("Q2", "A2");
        history.AddTurn("Q3", "A3");

        var snapshot = history.GetSnapshot();
        Assert.Equal(4, snapshot.Count);
        Assert.Equal("Q2", snapshot[0].Content);
        Assert.Equal("A2", snapshot[1].Content);
        Assert.Equal("Q3", snapshot[2].Content);
        Assert.Equal("A3", snapshot[3].Content);
    }

    [Fact]
    public void AddTurn_ZeroMaxTurnsStoresNothing()
    {
        var history = new ConversationHistory(maxTurns: 0);
        history.AddTurn("Q1", "A1");

        Assert.Equal(0, history.MessageCount);
        Assert.Empty(history.GetSnapshot());
    }

    [Fact]
    public void Clear_RemovesAllMessages()
    {
        var history = new ConversationHistory(maxTurns: 3);
        history.AddTurn("Q1", "A1");

        history.Clear();

        Assert.Equal(0, history.MessageCount);
        Assert.Empty(history.GetSnapshot());
    }
}
