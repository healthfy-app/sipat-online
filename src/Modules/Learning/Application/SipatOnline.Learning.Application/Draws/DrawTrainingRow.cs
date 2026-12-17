namespace SipatOnline.Learning.Application.Draws;

/// <summary>A training of the company, with the draws made at its end.</summary>
public sealed record DrawTrainingRow(Guid Id, string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt, IReadOnlyList<DrawSummary> Draws);
