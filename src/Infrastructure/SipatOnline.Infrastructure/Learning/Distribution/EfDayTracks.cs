using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Infrastructure.Learning;

/// <summary>The days of a company's training as rows: found, refreshed, placed and opened, in the transaction of who calls.</summary>
public sealed class EfDayTracks(PlatformDbContext db, DayTrackRefresh refresh) : IDayTracks
{
    public Task<bool> IsOverAsync(Guid tenantId, Guid sipatId, DateTimeOffset now, CancellationToken token) =>
        db.SipatEvents.AnyAsync(item => item.Id == sipatId && item.TenantId == tenantId && item.EndsAt <= now, token);

    public async Task<Guid?> FindAsync(Guid tenantId, Guid sipatId, Guid courseId, CancellationToken token) =>
        (await db.LearningTracks.SingleOrDefaultAsync(
            item => item.TenantId == tenantId && item.SipatEventId == sipatId && item.SourceCourseId == courseId, token))?.Id;

    public async Task<bool> RefreshAsync(Guid tenantId, Guid trackId, PlatformCourse course, bool over, CancellationToken token) =>
        await refresh.RefreshAsync(await TrackAsync(tenantId, trackId, token), course, over, token);

    public async Task PlaceAsync(Guid tenantId, Guid trackId, ProgramDay day, int position, CancellationToken token)
    {
        var track = await TrackAsync(tenantId, trackId, token);
        track.DayTitle = day.Title;
        track.DayPosition = position;
        track.CoursePosition = 1;
        track.DayDate = day.Date;
    }

    public async Task SetOpeningAsync(Guid tenantId, Guid sipatId, CancellationToken token)
    {
        var byDay = await db.SipatEvents.AnyAsync(sipat => sipat.Id == sipatId && sipat.TenantId == tenantId &&
            db.PlatformCourses.Any(course => course.Id == sipat.CourseId && course.OpensByDay), token);
        foreach (var track in await db.LearningTracks.OfCompany(tenantId).Where(item => item.SipatEventId == sipatId).ToListAsync(token))
            track.OpensOn = byDay ? track.DayDate : null;
    }

    public Task SaveAsync(CancellationToken token) => db.SaveChangesAsync(token);

    /// <summary>The row of the day, as this request already holds it (found, or just created) or read now.</summary>
    private async Task<LearningTrackEntity> TrackAsync(Guid tenantId, Guid trackId, CancellationToken token) =>
        db.LearningTracks.Local.SingleOrDefault(item => item.Id == trackId && item.TenantId == tenantId)
            ?? await db.LearningTracks.SingleAsync(item => item.Id == trackId && item.TenantId == tenantId, token);
}
