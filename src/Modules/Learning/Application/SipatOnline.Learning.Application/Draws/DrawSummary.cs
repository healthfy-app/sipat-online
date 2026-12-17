namespace SipatOnline.Learning.Application.Draws;

/// <summary>A draw in the list of a training.</summary>
public sealed record DrawSummary(Guid Id, DrawStatus Status, DrawMode Mode, IReadOnlyList<string> UnitNames, int People, DateTimeOffset CreatedAt, DateTimeOffset? PublishedAt);
