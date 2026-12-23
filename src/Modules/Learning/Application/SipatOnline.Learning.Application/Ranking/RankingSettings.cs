namespace SipatOnline.Learning.Application.Ranking;

/// <summary>What the company lets its participants see of the games ranking.</summary>
public sealed record RankingSettings(bool Visible, bool ShowGroups, bool FirstNameOnly, string? Prize)
{
    private const int MaximumPrizeLength = 200;

    /// <summary>The settings as they are kept: the prize without spaces around it, none when empty, cut at 200 characters.</summary>
    public RankingSettings Tidied()
    {
        var prize = Prize?.Trim();
        return this with { Prize = string.IsNullOrEmpty(prize) ? null : prize.Length > MaximumPrizeLength ? prize[..MaximumPrizeLength] : prize };
    }
}
