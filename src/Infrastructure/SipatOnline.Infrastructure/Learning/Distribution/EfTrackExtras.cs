using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Distribution;

namespace SipatOnline.Infrastructure.Learning;

/// <summary>Finds the company's track and its published content, and lets <see cref="BonusLessonMerge"/> bring the extras.</summary>
public sealed class EfTrackExtras(PlatformDbContext db, BonusLessonMerge bonus) : ITrackExtras
{
    public async Task<bool> MergeAsync(Guid tenantId, Guid trackId, PlatformCourse course, CancellationToken token)
    {
        var track = await db.LearningTracks.SingleAsync(item => item.Id == trackId && item.TenantId == tenantId, token);
        return track.CurrentRevisionId is Guid revisionId && await bonus.MergeAsync(track, revisionId, course, token);
    }
}
