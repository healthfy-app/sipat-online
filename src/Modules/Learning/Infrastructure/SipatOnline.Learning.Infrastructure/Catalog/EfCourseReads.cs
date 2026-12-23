using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Catalog;

public sealed class EfCourseReads(PlatformDbContext db) : ICourseReads
{
    public async Task<IReadOnlyList<PlatformCourse>> ListAsync(CancellationToken cancellationToken) =>
        (await db.PlatformCourses.WithContent().OrderBy(course => course.Title).ThenBy(course => course.Id).ToListAsync(cancellationToken))
        .Select(CourseRows.ToDomain).ToArray();

    public async Task<PlatformCourse?> FindAsync(Guid courseId, CancellationToken cancellationToken) =>
        (await db.PlatformCourses.WithContent().SingleOrDefaultAsync(course => course.Id == courseId, cancellationToken))?.ToDomain();

    public Task<bool> ExistsAsync(Guid courseId, CancellationToken cancellationToken) =>
        db.PlatformCourses.AnyAsync(course => course.Id == courseId, cancellationToken);
}
