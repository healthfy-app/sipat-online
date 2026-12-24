using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Catalog.Covers;

namespace SipatOnline.Learning.Infrastructure.Catalog;

/// <summary>The bytes in a table of their own, so listing the trainings never reads them; the type and the date, with the training.</summary>
public sealed class EfCourseCoverStore(PlatformDbContext db) : ICourseCoverStore
{
    public async Task<PlatformCourseCover?> FindAsync(Guid courseId, CancellationToken cancellationToken)
    {
        var found = await (from course in db.PlatformCourses.AsNoTracking()
                           join cover in db.PlatformCourseCovers.AsNoTracking() on course.Id equals cover.CourseId
                           where course.Id == courseId && course.CoverContentType != null
                           select new { cover.Data, course.CoverContentType }).SingleOrDefaultAsync(cancellationToken);
        return found is null ? null : new PlatformCourseCover(found.CoverContentType!, found.Data);
    }

    public async Task<bool> SetAsync(Guid courseId, PlatformCourseCover cover, DateTimeOffset at, CancellationToken cancellationToken)
    {
        var course = await db.PlatformCourses.SingleOrDefaultAsync(item => item.Id == courseId, cancellationToken);
        if (course is null) return false;
        var stored = await db.PlatformCourseCovers.SingleOrDefaultAsync(item => item.CourseId == courseId, cancellationToken);
        if (stored is null) db.PlatformCourseCovers.Add(new PlatformCourseCoverEntity { CourseId = courseId, Data = cover.Data });
        else stored.Data = cover.Data;
        course.CoverContentType = cover.ContentType;
        course.CoverUpdatedAt = at;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> RemoveAsync(Guid courseId, CancellationToken cancellationToken)
    {
        // the training first: stopped halfway, what is left is bytes nobody asks for, never a card that points to nothing
        var found = await db.PlatformCourses.Where(course => course.Id == courseId)
            .ExecuteUpdateAsync(set => set
                .SetProperty(course => course.CoverContentType, (string?)null)
                .SetProperty(course => course.CoverUpdatedAt, (DateTimeOffset?)null), cancellationToken) > 0;
        if (found) await db.PlatformCourseCovers.Where(item => item.CourseId == courseId).ExecuteDeleteAsync(cancellationToken);
        return found;
    }
}
