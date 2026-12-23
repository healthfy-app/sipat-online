using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Learning.Application.CompanyVideos;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Infrastructure.CompanyVideos;

public sealed class EfVideoCompanyStore(PlatformDbContext db) : IVideoCompanyStore
{
    public async Task<IReadOnlyList<VideoCompanies>> ListAsync(CancellationToken cancellationToken) =>
        (await db.CompanyVideos.AsNoTracking().ToListAsync(cancellationToken)).GroupBy(row => row.VideoId)
        .Select(video => new VideoCompanies(video.Key, [.. video.Select(row => row.TenantId)])).ToArray();

    public async Task<IReadOnlyList<ChangedVideo>> ChangeAsync(BulkVideoChange change, CancellationToken cancellationToken)
    {
        var videos = await db.PlatformCourseVideos.Where(video => change.VideoIds.Contains(video.Id)).Select(video => video.Id).ToListAsync(cancellationToken);
        var rows = await db.CompanyVideos.Where(row => videos.Contains(row.VideoId)).ToListAsync(cancellationToken);
        var changed = change.On(videos, rows.ToLookup(row => row.VideoId, row => row.TenantId));
        var kept = rows.ToDictionary(row => (row.VideoId, row.TenantId));
        db.CompanyVideos.RemoveRange(changed.SelectMany(video => video.Removed, (video, companyId) => kept[(video.VideoId, companyId)]));
        db.CompanyVideos.AddRange(changed.SelectMany(
            video => video.Added, (video, companyId) => new CompanyVideoEntity { VideoId = video.VideoId, TenantId = companyId }));
        await db.SaveChangesAsync(cancellationToken);
        return changed;
    }
}
