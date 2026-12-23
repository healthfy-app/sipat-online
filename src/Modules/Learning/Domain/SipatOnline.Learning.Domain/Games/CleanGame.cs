
namespace SipatOnline.Learning.Domain.Games;

/// <summary>A game ready to keep: its name trimmed and its questions cleaned.</summary>
public sealed record CleanGame(string Title, IReadOnlyList<GameQuestion> Questions);
