using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>The company changes what its participants see of the ranking.</summary>
public sealed record SaveRankingSettingsCommand(RankingSettings Settings);
