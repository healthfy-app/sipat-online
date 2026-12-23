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

    /// <summary>For the history: what is different from <paramref name="before"/>, and only that. Empty when nothing is.</summary>
    public string Since(RankingSettings before)
    {
        List<string> changed = [];
        if (Visible != before.Visible) changed.Add(Visible ? "aberto aos participantes" : "fechado aos participantes");
        if (ShowGroups != before.ShowGroups) changed.Add(ShowGroups ? "com a disputa entre setores e unidades" : "sem a disputa entre setores e unidades");
        if (FirstNameOnly != before.FirstNameOnly) changed.Add(FirstNameOnly ? "só o primeiro nome dos colegas" : "nome completo dos colegas");
        if (Prize != before.Prize) changed.Add(Prize is null ? "sem prêmio" : $"prêmio: {Prize}");
        return string.Join("; ", changed);
    }
}
