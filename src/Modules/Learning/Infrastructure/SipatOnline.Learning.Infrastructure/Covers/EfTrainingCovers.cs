using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Covers;

namespace SipatOnline.Learning.Infrastructure.Covers;

/// <summary>The cover of a day is kept with what the day delivered; the training's own, with its course.</summary>
public sealed class EfTrainingCovers(PlatformDbContext db, IPlatformCourseCatalogStore courses) : ITrainingCovers
{
    public async Task<PlatformCourseCover?> OfDayAsync(TenantId tenantId, Guid trackId, CancellationToken token)
    {
        var revision = db.LearningTracks.OfCompany(tenantId.Value).Where(track => track.Id == trackId).Select(track => track.CurrentRevisionId);
        // only the picture: the day's content kept beside it stays in the database
        var snapshot = await db.LearningContentSnapshots.AsNoTracking()
            .OfCompany(tenantId.Value).Where(item => revision.Contains(item.RevisionId))
            .Select(item => new { item.CoverData, item.CoverContentType }).SingleOrDefaultAsync(token);
        return snapshot is { CoverData: { } data, CoverContentType: { } contentType } ? new PlatformCourseCover(contentType, data) : null;
    }

    public async Task<PlatformCourseCover?> OfTrainingAsync(TenantId tenantId, Guid sipatId, CancellationToken token)
    {
        var courseId = await db.SipatEvents.AsNoTracking()
            .OfCompany(tenantId.Value).Where(sipat => sipat.Id == sipatId)
            .Select(sipat => (Guid?)sipat.CourseId)
            .SingleOrDefaultAsync(token);
        return courseId is { } id ? await courses.GetCoverAsync(id, token) : null;
    }
}
