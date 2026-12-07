using StardewModdingAPI;
using StardewValley;

namespace StardewAiChat.Services;

/// <summary>
/// Extracts live state from the current Stardew Valley session for AI context.
/// </summary>
public sealed class GameContextService
{
    public string? GetCurrentContextSummary()
    {
        if (!Context.IsWorldReady)
            return null;

        var season = Game1.currentSeason;
        var day = Game1.dayOfMonth;
        var year = Game1.year;
        var weather = Game1.isRaining ? "Raining" : Game1.isSnowing ? "Snowing" : "Sunny";
        var location = Game1.currentLocation?.Name ?? "Unknown";

        return $"Year {year}, {season} {day}, Weather: {weather}, Location: {location}";
    }
}
