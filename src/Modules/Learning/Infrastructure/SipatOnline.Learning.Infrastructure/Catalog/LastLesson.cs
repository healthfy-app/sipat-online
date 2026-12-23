using Microsoft.EntityFrameworkCore;

namespace SipatOnline.Learning.Infrastructure.Catalog;

/// <summary>The lesson a video goes to when nobody said which: the last one of the training.</summary>
internal static class LastLesson
{
    /// <summary>The name of the lesson a training starts with.</summary>
    public const string FirstTitle = "Aula 1";

    /// <summary>Its id. A training without lessons gets its first one, which also takes in the old videos that had none.</summary>
    public static async Task<Guid> OfAsync(PlatformDbContext db, Guid courseId, CancellationToken cancellationToken)
    {
        var last = await db.PlatformCourseLessons
            .Where(lesson => lesson.CourseId == courseId)
            .OrderByDescending(lesson => lesson.Position)
            .FirstOrDefaultAsync(cancellationToken);
        if (last is not null) return last.Id;

        last = new PlatformCourseLessonEntity { Id = Guid.NewGuid(), CourseId = courseId, Title = FirstTitle, Position = 0 };
        db.PlatformCourseLessons.Add(last);
        var orphans = await db.PlatformCourseVideoLinks
            .Where(link => link.CourseId == courseId && link.LessonId == null)
            .ToListAsync(cancellationToken);
        foreach (var orphan in orphans) orphan.LessonId = last.Id;
        return last.Id;
    }
}
