namespace SipatOnline.Learning.Infrastructure.Catalog;

/// <summary>The rows of a training read as its grid, and a game of it written as a row.</summary>
internal static class GridRows
{
    public static TrainingGrid Grid(
        IEnumerable<PlatformCourseLessonEntity> lessons, IEnumerable<PlatformCourseVideoLinkEntity> videos, IEnumerable<PlatformCourseModuleLinkEntity> games) => new(
        [.. lessons.Select(row => new GridLesson(row.Id, row.Title, row.Description, row.Date, row.Subject))],
        [.. videos.Select(row => new PlacedVideo(row.VideoId, row.LessonId, row.TitleOverride))],
        [.. games.Select(row => new GridGame(row.ModuleId, row.AfterVideoCount, row.Order, row.OpensLessonId))]);

    public static PlatformCourseModuleLinkEntity ToEntity(this GridGame game, Guid courseId) => new()
    {
        Id = Guid.NewGuid(),
        CourseId = courseId,
        ModuleId = game.ModuleId,
        AfterVideoCount = game.AfterVideoCount,
        Order = game.Order,
        OpensLessonId = game.OpensLessonId,
    };
}
