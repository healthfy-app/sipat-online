using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Infrastructure.Catalog;

/// <summary>The rows of a training of the catalog read as the training they keep.</summary>
internal static class CourseRows
{
    /// <summary>With everything it holds. One query per collection: joined, games x lessons x videos x checkpoints multiply the rows.</summary>
    public static IQueryable<PlatformCourseEntity> WithContent(this IQueryable<PlatformCourseEntity> courses) =>
        courses.AsNoTracking()
            .Include(course => course.ModuleLinks)
            .Include(course => course.Lessons)
            .Include(course => course.VideoLinks)
            .ThenInclude(link => link.Video)
            .ThenInclude(video => video.Checkpoints)
            .AsSplitQuery();

    public static PlatformCourse ToDomain(this PlatformCourseEntity entity)
    {
        // the lessons in order; old links without a lesson fall in an implicit "Aula 1" (its id is the training's)
        var realLessons = entity.Lessons.OrderBy(lesson => lesson.Position).ToList();
        var known = realLessons.Select(lesson => lesson.Id).ToHashSet();
        var orphanLinks = entity.VideoLinks
            .Where(link => link.LessonId is null || !known.Contains(link.LessonId.Value))
            .OrderBy(link => link.Position)
            .ToList();
        var groups = new List<(Guid Id, string Title, string? Description, List<PlatformCourseVideoLinkEntity> Links)>();
        if (orphanLinks.Count > 0) groups.Add((entity.Id, TrainingGrid.FirstLesson, null, orphanLinks));
        foreach (var lesson in realLessons)
        {
            groups.Add((lesson.Id, lesson.Title, lesson.Description,
                entity.VideoLinks.Where(link => link.LessonId == lesson.Id).OrderBy(link => link.Position).ToList()));
        }

        return new PlatformCourse(
            entity.Id,
            entity.Title,
            entity.Description,
            entity.CreatedAt,
            (PlatformCourseStatus)entity.Status,
            entity.GamificationEnabled,
            groups.SelectMany(group => group.Links.Select(link => VideoIn(link, group.Id))).ToArray(),
            entity.ModuleLinks
                .OrderBy(link => link.Order)
                .Select(link => new CourseModulePlacement(link.ModuleId, link.AfterVideoCount, link.OpensLessonId))
                .ToArray(),
            (GamificationGameType)entity.GameType,
            entity.CoverContentType,
            entity.CoverUpdatedAt,
            groups.Select(group => new PlatformCourseLesson(
                group.Id, group.Title, group.Description, group.Links.Select(link => link.VideoId).ToArray())).ToArray(),
            entity.CategoryId,
            entity.TenantId,
            entity.IsReadySipat,
            entity.OpensByDay);
    }

    public static PlatformCourseEntity ToEntity(this PlatformCourse course) =>
        new()
        {
            Id = course.Id,
            Title = course.Title,
            Description = course.Description,
            CreatedAt = course.CreatedAt,
            Status = (int)course.Status,
            GamificationEnabled = course.GamificationEnabled,
            GameType = (int)course.GameType,
            CoverContentType = course.CoverContentType,
            CoverUpdatedAt = course.CoverUpdatedAt,
            CategoryId = course.CategoryId,
            TenantId = course.TenantId,
            IsReadySipat = course.IsReadySipat,
            OpensByDay = course.OpensByDay
        };

    /// <summary>A video as this training shows it: the name it has here, beside the one of the library.</summary>
    private static PlatformCourseVideo VideoIn(PlatformCourseVideoLinkEntity link, Guid lessonId) =>
        link.Video.ToDomain(link.CourseId) with
        {
            Title = link.TitleOverride ?? link.Video.Title,
            LessonId = lessonId,
            LibraryTitle = link.Video.Title
        };
}
