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
        // whose assunto it was and the plans without it: the database does not take these by itself
        await db.CompanySubjects.Where(row => row.CourseId == courseId).ExecuteDeleteAsync(cancellationToken);
        await db.PlanSubjectExclusions.Where(row => row.CourseId == courseId).ExecuteDeleteAsync(cancellationToken);
        return true;
    }
}
