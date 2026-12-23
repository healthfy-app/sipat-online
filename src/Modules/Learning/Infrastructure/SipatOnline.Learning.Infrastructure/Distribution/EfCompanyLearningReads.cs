using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Learning.Infrastructure.Distribution;

/// <summary>Reads, for the operation, what one company published and the courses it already has.</summary>
public sealed class EfCompanyLearningReads(PlatformDbContext db) : ICompanyLearningReads
{
    public Task<bool> ActiveAsync(Guid tenantId, CancellationToken token) =>
        db.Tenants.AnyAsync(item => item.Id == tenantId && item.IsActive, token);

    public async Task<IReadOnlyList<DistributionEvent>> PublishedEventsAsync(Guid tenantId, CancellationToken token) =>
        await db.SipatEvents.AsNoTracking().OfCompany(tenantId).Where(item => item.Status == SipatEventStatus.Published)
            .OrderBy(item => item.Title).Select(item => new DistributionEvent(item.Id, item.Title)).ToArrayAsync(token);

    public async Task<IReadOnlyList<DistributionCourse>> CoursesAsync(Guid tenantId, CancellationToken token) =>
        await db.LearningTracks.AsNoTracking().OfCompany(tenantId)
            .OrderBy(item => item.Title).Select(item => new DistributionCourse(item.Id, item.SourceCourseId, item.Title, item.SipatEventId)).ToArrayAsync(token);
}
