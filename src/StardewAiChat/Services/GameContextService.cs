using System.Text;
using StardewModdingAPI;
using StardewValley;

namespace StardewAiChat.Services;

/// <summary>
/// Extracts live state from the current Stardew Valley session for AI context.
/// </summary>
public sealed class GameContextService
{
    private const int MaxQuests = 5;
    private const int MaxFriends = 3;
    private const int MaxInventoryItems = 8;

    public string? GetCurrentContextSummary()
    {
        if (!Context.IsWorldReady)
            return null;

        var player = Game1.player;
        var summary = new StringBuilder();

        summary.Append($"Year {Game1.year}, {Game1.currentSeason} {Game1.dayOfMonth}, weather {GetWeather()}");
        summary.Append($", {Game1.timeOfDay / 100:00}:{Game1.timeOfDay % 100:00} at {Game1.currentLocation?.Name ?? "Unknown"}");
        summary.Append($". Money {player.Money}g, stamina {(int)player.Stamina}/{(int)player.MaxStamina}");
        summary.Append($", deepest mine level {player.deepestMineLevel}");
        summary.Append($". Skills: farming {player.FarmingLevel}, mining {player.MiningLevel}, foraging {player.ForagingLevel}");
        summary.Append($", fishing {player.FishingLevel}, combat {player.CombatLevel}");

        AppendQuests(summary, player);
        AppendFriends(summary, player);
        AppendInventory(summary, player);

        return summary.ToString();
    }

    /// <summary>
    /// Slow-changing context used for cache keys. Deliberately leaves out the clock,
    /// money, stamina, quests, and inventory so repeating a question can hit the cache.
    /// </summary>
    public string? GetCacheSignature()
    {
        if (!Context.IsWorldReady)
            return null;

        return $"Year {Game1.year}, {Game1.currentSeason} {Game1.dayOfMonth}, {GetWeather()}, {Game1.currentLocation?.Name ?? "Unknown"}";
    }

    private static string GetWeather()
    {
        if (Game1.isRaining)
            return Game1.isLightning ? "thunderstorm" : "raining";

        if (Game1.isSnowing)
            return "snowing";

        if (Game1.isDebrisWeather)
            return "windy";

        return "sunny";
    }

    private static void AppendQuests(StringBuilder summary, Farmer player)
    {
        var quests = new List<string>();

        foreach (var quest in player.questLog)
        {
            if (quest is null || !quest.accepted.Value || quest.completed.Value)
                continue;

            var title = quest.questTitle;
            var objective = quest.currentObjective;
            var text = string.IsNullOrWhiteSpace(objective) ? title : $"{title} - {objective}";
            if (!string.IsNullOrWhiteSpace(text))
                quests.Add(text.Trim());

            if (quests.Count >= MaxQuests)
                break;
        }

        summary.Append(quests.Count == 0
            ? ". No active quests"
            : $". Active quests: {string.Join("; ", quests)}");
    }

    private static void AppendFriends(StringBuilder summary, Farmer player)
    {
        var friends = new List<(string Name, int Points)>();

        foreach (var pair in player.friendshipData.Pairs)
        {
            var name = pair.Key;
            var points = pair.Value?.Points ?? 0;
            if (string.IsNullOrWhiteSpace(name))
                continue;

            friends.Add((name, points));
        }

        if (friends.Count == 0)
            return;

        var top = friends
            .OrderByDescending(entry => entry.Points)
            .Take(MaxFriends)
            .Select(entry => $"{entry.Name} {entry.Points} points");

        summary.Append($". Closest friendships: {string.Join(", ", top)}");
    }

    private static void AppendInventory(StringBuilder summary, Farmer player)
    {
        var items = new List<string>();

        foreach (var item in player.Items)
        {
            if (item is null)
                continue;

            items.Add(item.Stack > 1 ? $"{item.Stack}x {item.DisplayName}" : item.DisplayName);
            if (items.Count >= MaxInventoryItems)
                break;
        }

        if (items.Count > 0)
            summary.Append($". Carrying: {string.Join(", ", items)}");
    }
}
