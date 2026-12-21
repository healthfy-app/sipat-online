namespace SipatOnline.Learning.Application.Ranking;

/// <summary>What the company lets its participants see of the games ranking.</summary>
public sealed record RankingSettings(bool Visible, bool ShowGroups, bool FirstNameOnly, string? Prize)
{
    private const int MaximumPrizeLength = 200;

    /// <summary>The prize as it is kept: without spaces around it, none when empty, cut at 200 characters.</summary>
    public static string? TidyPrize(string? prize)
    {
        var trimmed = prize?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed.Length > MaximumPrizeLength ? trimmed[..MaximumPrizeLength] : trimmed;
    }
}
