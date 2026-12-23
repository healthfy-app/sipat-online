namespace SipatOnline.Learning.Application.Reports;

public sealed record LearningTrackSummary(
    Guid Id,
    Guid SipatEventId,
    string Title,
    string? Description,
    int RevisionNumber,
    int LessonCount,
    bool IsPublished);
