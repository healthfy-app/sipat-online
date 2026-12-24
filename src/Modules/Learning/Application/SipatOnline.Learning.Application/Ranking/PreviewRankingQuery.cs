using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>The ranking as the company's people see it, for who administrates it.</summary>
public sealed record PreviewRankingQuery(RankingAsked Asked);
