using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Catalog;

public sealed class EfCourseStore(PlatformDbContext db) : ICourseStore
{
    public async Task AddAsync(PlatformCourse course, CancellationToken cancellationToken)
    {
        db.PlatformCourses.Add(course.ToEntity());
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(Guid courseId, CourseDetails details, CancellationToken cancellationToken)
    {
        var course = await db.PlatformCourses.SingleOrDefaultAsync(item => item.Id == courseId, cancellationToken);
        if (course is null) return false;
        course.Title = details.Title;
        course.Description = details.Description;
        course.Status = (int)details.Status;
        course.GamificationEnabled = details.GamificationEnabled;
        course.GameType = (int)details.GameType;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> SetCategoryAsync(Guid courseId, Guid? categoryId, CancellationToken cancellationToken) =>
        await db.PlatformCourses.Where(course => course.Id == courseId)
            .ExecuteUpdateAsync(set => set.SetProperty(course => course.CategoryId, categoryId), cancellationToken) > 0;

    public async Task<bool> SetReadySipatAsync(Guid courseId, bool ready, CancellationToken cancellationToken) =>
        await db.PlatformCourses.Where(course => course.Id == courseId)
            .ExecuteUpdateAsync(set => set.SetProperty(course => course.IsReadySipat, ready), cancellationToken) > 0;

    public async Task<bool> DeleteAsync(Guid courseId, CancellationToken cancellationToken)
    {
        var course = await db.PlatformCourses.SingleOrDefaultAsync(item => item.Id == courseId, cancellationToken);
        if (course is null) return false;
        // links, lessons, cover and module links go with it (cascade); videos and delivered tracks are untouched
        db.PlatformCourses.Remove(course);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task DuplicateAsync(Guid sourceCourseId, PlatformCourse copy, CancellationToken cancellationToken)
    {
        var entity = copy.ToEntity();
        await CopyVideosAsync(sourceCourseId, entity, cancellationToken);
        await CopyGamesAsync(sourceCourseId, entity, cancellationToken);
        db.PlatformCourses.Add(entity);
        await db.SaveChangesAsync(cancellationToken);

        // what hangs on the videos and on the training itself, once they are there
        await CopyCheckpointsAsync(sourceCourseId, entity.Id, cancellationToken);
        await CopyCoverAsync(sourceCourseId, entity.Id, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task CopyVideosAsync(Guid sourceCourseId, PlatformCourseEntity copy, CancellationToken cancellationToken)
    {
        var links = await db.PlatformCourseVideoLinks.AsNoTracking()
            .Where(link => link.CourseId == sourceCourseId).OrderBy(link => link.Position).ToListAsync(cancellationToken);
        var lessons = await db.PlatformCourseLessons.AsNoTracking()
            .Where(lesson => lesson.CourseId == sourceCourseId).OrderBy(lesson => lesson.Position).ToListAsync(cancellationToken);
        var copied = new Dictionary<Guid, Guid>();
        foreach (var lesson in lessons)
            copied[lesson.Id] = AddLesson(copy, lesson.Title, lesson.Description, lesson.Position);

        Guid? first = null;
        foreach (var link in links)
        {
            Guid? lessonId = link.LessonId is { } source && copied.TryGetValue(source, out var mapped) ? mapped : null;
            copy.VideoLinks.Add(new PlatformCourseVideoLinkEntity
            {
                CourseId = copy.Id,
                VideoId = link.VideoId,
                Position = link.Position,
                // old links without a lesson become the "Aula 1" of the copy
                LessonId = lessonId ?? (first ??= AddLesson(copy, LastLesson.FirstTitle, null, position: -1)),
                TitleOverride = link.TitleOverride
            });
        }
    }

    private static Guid AddLesson(PlatformCourseEntity course, string title, string? description, int position)
    {
        var lesson = new PlatformCourseLessonEntity
        {
            Id = Guid.NewGuid(),
            CourseId = course.Id,
            Title = title,
            Description = description,
            Position = position
        };
        course.Lessons.Add(lesson);
        return lesson.Id;
    }

    private async Task CopyGamesAsync(Guid sourceCourseId, PlatformCourseEntity copy, CancellationToken cancellationToken)
    {
        foreach (var link in await db.PlatformCourseModuleLinks.AsNoTracking()
            .Where(link => link.CourseId == sourceCourseId).ToListAsync(cancellationToken))
        {
            copy.ModuleLinks.Add(new PlatformCourseModuleLinkEntity
            {
                Id = Guid.NewGuid(),
                CourseId = copy.Id,
                ModuleId = link.ModuleId,
                AfterVideoCount = link.AfterVideoCount,
                Order = link.Order
            });
        }
    }

    /// <summary>The games in the middle of its videos come along: the copy has its own from now on.</summary>
    private async Task CopyCheckpointsAsync(Guid sourceCourseId, Guid copyId, CancellationToken cancellationToken)
    {
        foreach (var checkpoint in await db.PlatformVideoCheckpoints.AsNoTracking()
            .Where(checkpoint => checkpoint.CourseId == sourceCourseId).ToListAsync(cancellationToken))
        {
            db.PlatformVideoCheckpoints.Add(new PlatformVideoCheckpointEntity
            {
                Id = Guid.NewGuid(),
                CourseId = copyId,
                VideoId = checkpoint.VideoId,
                ModuleId = checkpoint.ModuleId,
                TimeMilliseconds = checkpoint.TimeMilliseconds
            });
        }
    }

    private async Task CopyCoverAsync(Guid sourceCourseId, Guid copyId, CancellationToken cancellationToken)
    {
        if (await db.PlatformCourseCovers.AsNoTracking().SingleOrDefaultAsync(item => item.CourseId == sourceCourseId, cancellationToken) is { } cover)
            db.PlatformCourseCovers.Add(new PlatformCourseCoverEntity { CourseId = copyId, Data = cover.Data });
    }
}
