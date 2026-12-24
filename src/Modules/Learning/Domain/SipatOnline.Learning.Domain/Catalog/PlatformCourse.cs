using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Domain.Catalog;

public sealed record PlatformCourse(
    Guid Id,
    string Title,
    string? Description,
    DateTimeOffset CreatedAt,
    PlatformCourseStatus Status,
    bool GamificationEnabled,
    IReadOnlyList<PlatformCourseVideo> Videos,
    IReadOnlyList<CourseModulePlacement> Modules,
    GamificationGameType GameType = GamificationGameType.Quiz,
    string? CoverContentType = null,
    DateTimeOffset? CoverUpdatedAt = null,
    IReadOnlyList<PlatformCourseLesson>? Lessons = null,
    Guid? CategoryId = null,
    // the company the training belongs to; null for a model of the operation
    Guid? TenantId = null,
    // a model offered whole as a ready SIPAT (what a Bronze company picks)
    bool IsReadySipat = false,
    // its days open to the participants each on its own date
    bool OpensByDay = false)
{
    /// <summary>A model made by the operation, for every company; the others are the days of a company's own training.</summary>
    public bool IsOfTheOperation => TenantId is null;

    /// <summary>Whether it has the place asked for a game, as it is now: after one of its videos, or at the start of one of its days.</summary>
    public bool Has(CourseModulePlacement place) =>
        place.AfterVideoCount >= 0 && place.AfterVideoCount <= Videos.Count &&
        (place.OpensLessonId is not { } opened || Lessons?.Any(lesson => lesson.Id == opened) == true);
}
