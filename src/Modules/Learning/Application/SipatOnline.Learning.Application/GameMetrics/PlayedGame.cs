using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.GameMetrics;

/// <summary>A game with what the people of a company made in it.</summary>
public sealed record PlayedGame(GameModule Game, int Players, double Stars, double Points, int Likes, int Dislikes, IReadOnlyList<GivenAnswer> Answers);
