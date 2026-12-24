namespace SipatOnline.Learning.Application.Draws.Board;

/// <summary>A training of the company, with its draws: the ones set ahead in its days and the ones made by hand.</summary>
public sealed record DrawTrainingRow(Guid Id, string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt, IReadOnlyList<DrawSummary> Draws);
