using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>The periods a ranking is counted in: since always, the last seven days, or today in Brasília.</summary>
public static class RankingPeriod
{
    public const string All = "all", Week = "week", Today = "today";

    /// <summary>The period asked for; anything else is since always.</summary>
    public static string Of(string? value) => value is Week or Today ? value : All;

    /// <summary>Since when a game counts in <paramref name="period"/>; null is since always.</summary>
    public static DateTimeOffset? Since(string period, DateTimeOffset now) => period switch
    {
        Today => new DateTimeOffset(now.ToOffset(Brasilia.Offset).Date, Brasilia.Offset).ToUniversalTime(),
        Week => now.AddDays(-7),
        _ => null
    };
}
