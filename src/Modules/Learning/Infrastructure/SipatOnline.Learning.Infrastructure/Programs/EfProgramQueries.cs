using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Application.Programs.Weeks;
using SipatOnline.Learning.Domain.Audiences;
using SipatOnline.Learning.Infrastructure.Reach;

namespace SipatOnline.Learning.Infrastructure.Programs;

public sealed class EfProgramQueries(PlatformDbContext db, TrainingReach reach) : IProgramQueries
{
    public async Task<IReadOnlyList<SipatWeekInfo>> WeeksAsync(CancellationToken cancellationToken) =>
        (await (from sipat in db.SipatEvents.AsNoTracking()
                join tenant in db.Tenants.AsNoTracking() on sipat.TenantId equals tenant.Id
                select new
                {
                    sipat.CourseId,
                    sipat.Id,
                    sipat.TenantId,
                    sipat.Title,
                    tenant.Name,
                    sipat.Status,
                    sipat.StartsAt,
                    sipat.EndsAt,
                    Days = db.PlatformCourseLessons.Count(lesson => lesson.CourseId == sipat.CourseId),
                })
            .ToListAsync(cancellationToken))
        .Select(row => new SipatWeekInfo(row.CourseId, row.Id, row.TenantId, row.Title, row.Name, row.Status.ToString(), row.StartsAt, row.EndsAt, row.Days))
        .ToArray();

    public Task<IReadOnlyList<SubjectVideos>> OperationSubjectsAsync(CancellationToken cancellationToken) =>
        SubjectsAsync(db.PlatformCourses, cancellationToken);

    public Task<IReadOnlyList<SubjectVideos>> OperationSubjectsWithAsync(Guid videoId, CancellationToken cancellationToken) =>
        SubjectsAsync(db.PlatformCourses.Where(course => course.VideoLinks.Any(link => link.VideoId == videoId)), cancellationToken);

    private static async Task<IReadOnlyList<SubjectVideos>> SubjectsAsync(IQueryable<PlatformCourseEntity> courses, CancellationToken cancellationToken) =>
        (await courses.AsNoTracking().OfThePlatform()
            .Select(course => new { course.Id, course.Status, Videos = course.VideoLinks.Select(link => link.VideoId).ToList() })
            .ToListAsync(cancellationToken))
        .Select(course => new SubjectVideos(course.Id, (PlatformCourseStatus)course.Status, course.Videos)).ToArray();

    public async Task<IReadOnlyList<ProgramSummaryRow>> SummariesAsync(CancellationToken cancellationToken)
    {
        var rows = await (await reach.VisibleAsync(db.SipatEvents.AsNoTracking(), cancellationToken))
            .Select(sipat => new
            {
                sipat.Id,
                sipat.CourseId,
                Days = db.PlatformCourseLessons.Count(lesson => lesson.CourseId == sipat.CourseId),
                Videos = db.PlatformCourseVideoLinks.Count(link => link.CourseId == sipat.CourseId),
                Duration = db.PlatformCourseVideoLinks.Where(link => link.CourseId == sipat.CourseId).Sum(link => (long?)link.Video.DurationMilliseconds) ?? 0,
                Cover = db.PlatformCourses.Where(course => course.Id == sipat.CourseId && course.CoverContentType != null).Select(course => course.CoverUpdatedAt).FirstOrDefault(),
                HasCover = db.PlatformCourses.Any(course => course.Id == sipat.CourseId && course.CoverContentType != null),
                OpensByDay = db.PlatformCourses.Any(course => course.Id == sipat.CourseId && course.OpensByDay),
            })
            .ToListAsync(cancellationToken);
        // who each training is for: the groups marked on it (none is the whole company)
        var listed = rows.Select(row => row.Id).ToArray();
        var targets = (await db.SipatEventTargets.AsNoTracking().Where(target => listed.Contains(target.SipatEventId)).ToListAsync(cancellationToken))
            .ToLookup(target => target.SipatEventId, target => new AudienceTarget(target.UnitId, target.SectorId));
        return rows
            .Select(row => new ProgramSummaryRow(row.Id, row.CourseId, row.Days, row.Videos, row.Duration, row.Cover, row.HasCover, row.OpensByDay,
                targets[row.Id].ToArray()))
            .ToArray();
    }
}
