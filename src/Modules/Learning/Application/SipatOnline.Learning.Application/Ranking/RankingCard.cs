namespace SipatOnline.Learning.Application.Ranking;

/// <summary>A participant's own card. Without a point it has no position, and they are not in the list.</summary>
public sealed record RankingCard(int? Position, int Points, int Stars, int Games, string? Avatar, PlayerAhead? Ahead);
