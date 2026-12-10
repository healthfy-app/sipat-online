using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Games;

/// <summary>A game ready to keep: its name trimmed and its questions cleaned.</summary>
public sealed record CleanGame(string Title, IReadOnlyList<GameQuestion> Questions);
