
namespace SipatOnline.Learning.Domain.Games;

/// <summary>A game ready to keep: its name trimmed, its kind known and its questions cleaned.</summary>
public sealed record CleanGame(string Title, GamificationGameType GameType, IReadOnlyList<GameQuestion> Questions);
