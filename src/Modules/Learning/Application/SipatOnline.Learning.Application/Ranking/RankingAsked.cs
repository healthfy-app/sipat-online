namespace SipatOnline.Learning.Application.Ranking;

/// <summary>What a page asks of the ranking, as it comes in its address.</summary>
/// <param name="Top">How many of the first ones to show: the participant opens more by tapping the dots. None, for who only wants their own place.</param>
public sealed record RankingAsked(string? By = null, string? Scope = null, string? Period = null, int? Top = null)
{
    private const int Usual = 10;

    /// <summary>The most that can be opened of the list: it stays light for thousands of people.</summary>
    private const int Most = 500;

    /// <summary>How many of the first ones are shown.</summary>
    public int First => Math.Clamp(Top ?? Usual, 0, Most);
}
