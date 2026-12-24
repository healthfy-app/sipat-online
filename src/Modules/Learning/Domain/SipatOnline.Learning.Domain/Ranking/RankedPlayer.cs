namespace SipatOnline.Learning.Domain.Ranking;

/// <summary>A person in a ranking, with the place they are in.</summary>
public sealed record RankedPlayer(int Position, RankingPlayer Player);
