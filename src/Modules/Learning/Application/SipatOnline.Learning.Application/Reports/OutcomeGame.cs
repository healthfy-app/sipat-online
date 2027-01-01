namespace SipatOnline.Learning.Application.Reports;

/// <summary>What a person made of one game of a day. A game taken out of the library since then has no title to say.</summary>
public sealed record OutcomeGame(Guid TrackId, string? Title, string Outcome, int Stars, int Score, DateTimeOffset RecordedAt);
