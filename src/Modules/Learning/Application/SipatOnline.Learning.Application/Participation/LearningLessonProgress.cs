using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Participation;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>A video of a day and how far the participant is in it.</summary>
public sealed record LearningLessonProgress(
    Guid Id,
    string Title,
    string? Description,
    int Position,
    long DurationMilliseconds,
    long LastPlaybackPositionMilliseconds,
    int WatchedPercentage,
    bool IsCompleted,
    DateTimeOffset? CompletedAt,
    string? SectionTitle = null,
    long WatchedMilliseconds = 0,
    bool IsBonus = false,
    string? Provider = null,
    string? ExternalId = null,
    string? ThumbnailUrl = null)
{
    public static LearningLessonProgress Of(DeliveredLesson lesson, IDayDoor door)
    {
        var external = LessonReference.TryParseExternal(lesson.Reference, out var provider, out var externalId);
        var progress = lesson.Progress;
        return new LearningLessonProgress(
            lesson.Id,
            lesson.Title,
            lesson.Description,
            lesson.Position,
            lesson.DurationMilliseconds,
            progress?.LastPlaybackPositionMilliseconds ?? 0,
            progress?.WatchedPercentage ?? 0,
            progress?.IsCompleted ?? false,
            progress?.CompletedAt,
            lesson.SectionTitle,
            progress?.WatchedMilliseconds ?? 0,
            lesson.IsBonus,
            external ? provider.ToString() : null,
            external ? externalId : null,
            LessonPicture.Address(lesson, door));
    }
}
