namespace SipatOnline.Learning.Domain.Games;

/// <summary>A game as it is written: its name, its kind, its questions and the rest of its content.</summary>
/// <param name="GameType">None when what was written is not a kind there is.</param>
public sealed record GameDefinition(string? Title, GamificationGameType? GameType, IReadOnlyList<GameQuestion>? Questions, GameContent? Content);
