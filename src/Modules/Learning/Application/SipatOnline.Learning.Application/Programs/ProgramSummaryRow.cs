using SipatOnline.Learning.Application.Audiences;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>A training of the company as its card is read, before the reach of who asks is applied.</summary>
public sealed record ProgramSummaryRow(
    Guid Id,
    Guid CourseId,
    int Days,
    int Videos,
    long DurationMilliseconds,
    DateTimeOffset? CoverUpdatedAt,
    bool HasCover,
    bool OpensByDay,
    IReadOnlyList<AudienceTarget> Targets);
