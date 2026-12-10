using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Programs;

namespace SipatOnline.Learning.Infrastructure.Programs;

public sealed class EfProgramContents(PlatformDbContext db, TimeProvider clock) : IProgramContents
{
    public Task<bool> IsTemplateAsync(Guid courseId, CancellationToken cancellationToken) =>
        db.PlatformCourses.AnyAsync(course => course.Id == courseId && course.TenantId == null, cancellationToken);

    public async Task<ProgramContent?> FindAsync(Guid courseId, bool template, CancellationToken cancellationToken)
    {
        var course = template
            ? await db.PlatformCourses.SingleOrDefaultAsync(item => item.Id == courseId && item.TenantId == null, cancellationToken)
            : await db.PlatformCourses.SingleAsync(item => item.Id == courseId, cancellationToken);
        return course is null ? null : new ProgramContent(course.Id, course.EndsOn, course.OpensByDay);
    }

    public void SetSchedule(Guid courseId, DateOnly? endsOn, bool opensByDay)
    {
        var course = db.PlatformCourses.Local.FirstOrDefault(item => item.Id == courseId)
            ?? throw new InvalidOperationException("The content is changed only after it is found.");
        course.EndsOn = endsOn;
        course.OpensByDay = opensByDay;
    }

    public async Task<TrainingSchedule> ScheduleAsync(Guid courseId, CancellationToken cancellationToken) =>
        await db.PlatformCourses.AsNoTracking().Where(course => course.Id == courseId)
            .Select(course => new TrainingSchedule(course.EndsOn, course.OpensByDay)).SingleOrDefaultAsync(cancellationToken) ?? new TrainingSchedule(null, false);

    public async Task CopyCoverAsync(Guid fromCourseId, Guid toCourseId, CancellationToken cancellationToken)
    {
        var source = await db.PlatformCourses.AsNoTracking().SingleAsync(course => course.Id == fromCourseId, cancellationToken);
        var cover = await db.PlatformCourseCovers.AsNoTracking().SingleOrDefaultAsync(item => item.CourseId == fromCourseId, cancellationToken);
        var target = await db.PlatformCourses.SingleAsync(course => course.Id == toCourseId, cancellationToken);
        if (cover is null || source.CoverContentType is null || target.CoverContentType is not null) return;
        db.PlatformCourseCovers.Add(new PlatformCourseCoverEntity { CourseId = toCourseId, Data = cover.Data });
        target.CoverContentType = source.CoverContentType;
        target.CoverUpdatedAt = clock.GetUtcNow();
    }
}
