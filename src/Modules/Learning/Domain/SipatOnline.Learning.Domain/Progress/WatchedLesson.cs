using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Progress;

/// <summary>
/// The video someone watches: who they are, the day it was given to them in and which version of that day, how long it is and
/// how much of it completes it.
/// </summary>
public sealed record WatchedLesson(
    TenantId TenantId,
    Guid ParticipantId,
    Guid TrackId,
    Guid RevisionId,
    Guid LessonId,
    long DurationMilliseconds,
    int CompletionThresholdPercent);
