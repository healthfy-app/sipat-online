using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>A day without its videos: its numbers, its place in the training and the training it is of.</summary>
public sealed record LearningTrackCard(
    Guid Id,
    Guid SipatEventId,
    string Title,
    string? Description,
    int RevisionNumber,
    int LessonCount,
    int CompletedLessonCount,
    int ProgressPercentage,
    string? CoverUrl = null,
    string? DayTitle = null,
    int? DayPosition = null,
    int? CoursePosition = null,
    DateOnly? DayDate = null,
    long DurationMilliseconds = 0,
    string? SipatTitle = null,
    DateTimeOffset? SipatStartsAt = null,
    string? SipatStatus = null,
    DateTimeOffset? SipatEndsAt = null,
    // the cover of the training (as its "Conteúdos" card shows it), with its version; null when it has none
    string? SipatCoverUrl = null,
    // the date the day opens on, in a training whose days open each on its own (null: open since it was delivered)
    DateOnly? OpensOn = null,
    // it has not opened yet, as the participant it is closed for is told
    bool IsLocked = false)
{
    public static LearningTrackCard Of(DeliveredDay day, IReadOnlyList<LearningLessonProgress> lessons)
    {
        // extras are listed in their place but never counted
        var counted = lessons.Where(lesson => !lesson.IsBonus).ToArray();
        var completed = counted.Count(lesson => lesson.IsCompleted);
        var duration = counted.Sum(lesson => lesson.DurationMilliseconds);
        var training = day.Training;
        return new LearningTrackCard(
            day.TrackId,
            day.SipatEventId,
            day.Title,
            day.Description,
            day.RevisionNumber,
            counted.Length,
            completed,
            DayProgress.Percentage(counted.Length, completed, duration, counted.Sum(lesson => lesson.WatchedMilliseconds)),
            day.HasCover ? $"/api/learning/tracks/{day.TrackId:D}/cover?v={day.RevisionId:N}" : null,
            day.Place.Title,
            day.Place.Position,
            day.Place.CoursePosition,
            day.Place.Date,
            duration,
            training?.Title,
            training?.StartsAt,
            training?.Status,
            training?.EndsAt,
            training is { HasCover: true }
                ? $"/api/learning/tracks/{day.TrackId:D}/training-cover?v={training.CoverUpdatedAt?.ToUnixTimeMilliseconds() ?? 0}"
                : null,
            day.Place.OpensOn);
    }
}
