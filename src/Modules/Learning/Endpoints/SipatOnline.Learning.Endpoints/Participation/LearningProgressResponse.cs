using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Learning.Endpoints.Participation;

public sealed record LearningProgressResponse(
    Guid LessonId,
    long LastPlaybackPositionMilliseconds,
    long DurationMilliseconds,
    int WatchedPercentage,
    bool IsCompleted,
    DateTimeOffset FirstStartedAt,
    DateTimeOffset LastAccessedAt,
    DateTimeOffset? CompletedAt)
{
    public static LearningProgressResponse From(LearningProgress progress) => new(
        progress.LessonId,
        progress.LastPlaybackPositionMilliseconds,
        progress.DurationMilliseconds,
        progress.WatchedPercentage,
        progress.IsCompleted,
        progress.FirstStartedAt,
        progress.LastAccessedAt,
        progress.CompletedAt);
}
