namespace SipatOnline.Learning.Domain.Ranking;

/// <summary>The people a number of the ranking counts: who played, who has made no point yet or, with any other word, everyone.</summary>
public static class RankingHeadcount
{
    public const string Players = "players", Pointless = "pointless";

    public static bool Counts(string? headcount, RankingPlayer player) => headcount switch
    {
        Players => player.HasPlayed,
        Pointless => !player.HasPlace,
        _ => true
    };
}
