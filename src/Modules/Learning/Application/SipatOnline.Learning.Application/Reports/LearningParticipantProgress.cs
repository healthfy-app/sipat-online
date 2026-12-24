namespace SipatOnline.Learning.Application.Reports;

public sealed record LearningParticipantProgress(
    Guid ParticipantId,
    string LoginIdentifier,
    string DisplayName,
    Guid TrackId,
    string TrackTitle,
    DateTimeOffset AssignedAt,
    int LessonCount,
    int CompletedLessonCount,
    int ProgressPercentage,
    bool IsCompleted,
    long WatchedMilliseconds = 0,
    DateTimeOffset? CompletedAt = null,
    DateTimeOffset? LastAccessedAt = null,
    Guid? SipatEventId = null,
    string? SipatTitle = null,
    DateTimeOffset? SipatStartsAt = null,
    DateTimeOffset? SipatEndsAt = null,
    string? SipatStatus = null,
    int? DayPosition = null,
    DateOnly? OpensOn = null);
