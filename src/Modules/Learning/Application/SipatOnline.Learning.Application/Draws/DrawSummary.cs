using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>A draw in the list of a training; a draw set ahead with its name, its day (position from 1) and the moment it is drawn.</summary>
public sealed record DrawSummary(Guid Id, DrawStatus Status, DrawMode Mode, IReadOnlyList<string> UnitNames, int People, DateTimeOffset CreatedAt, DateTimeOffset? PublishedAt,
    string? Name = null, int? DayNumber = null, DateTimeOffset? ScheduledAt = null, int Prizes = 0);
