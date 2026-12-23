
namespace SipatOnline.Learning.Domain.Games;

/// <summary>A game as it is written: its name, its kind, its questions and the rest of its content.</summary>
public sealed record GameDefinition(string? Title, GamificationGameType GameType, IReadOnlyList<GameQuestion>? Questions, GameContent? Content);
