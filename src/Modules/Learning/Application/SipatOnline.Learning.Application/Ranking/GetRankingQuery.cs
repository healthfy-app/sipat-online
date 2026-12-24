using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>The ranking, for the participant asking.</summary>
public sealed record GetRankingQuery(RankingAsked Asked);
