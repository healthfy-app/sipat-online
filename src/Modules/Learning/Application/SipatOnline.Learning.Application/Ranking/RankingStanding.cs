using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>How the ranking is in a company: what it lets its participants see, and whether its plan has games (without them there is no ranking).</summary>
public sealed record RankingStanding(RankingSettings Settings, bool InPlan);
