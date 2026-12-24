using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>What the history says of the ranking of a company.</summary>
public static class RankingWords
{
    /// <summary>What is different in the settings, and only that. Empty when nothing is.</summary>
    public static string Changed(RankingSettings before, RankingSettings now)
    {
        List<string> changed = [];
        if (now.Visible != before.Visible) changed.Add(now.Visible ? "aberto aos participantes" : "fechado aos participantes");
        if (now.ShowGroups != before.ShowGroups) changed.Add(now.ShowGroups ? "com a disputa entre setores e unidades" : "sem a disputa entre setores e unidades");
        if (now.FirstNameOnly != before.FirstNameOnly) changed.Add(now.FirstNameOnly ? "só o primeiro nome dos colegas" : "nome completo dos colegas");
        if (now.Prize != before.Prize) changed.Add(now.Prize is null ? "sem prêmio" : $"prêmio: {now.Prize}");
        return string.Join("; ", changed);
    }
}
