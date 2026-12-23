namespace SipatOnline.Learning.Infrastructure.Ranking;

/// <summary>How long what the ranking adds up over a whole company is kept.</summary>
public sealed class RankingMemoryOptions
{
    public const string SectionName = "SipatOnline:RankingMemory";

    /// <summary>What someone makes in a game shows in the ranking after this time at most.</summary>
    private static readonly TimeSpan Longest = TimeSpan.FromMinutes(10);

    public TimeSpan Kept { get; set; } = TimeSpan.FromSeconds(20);

    // the memory counts in whole milliseconds
    public bool IsValid => Kept.TotalMilliseconds >= 1 && Kept <= Longest;
}
