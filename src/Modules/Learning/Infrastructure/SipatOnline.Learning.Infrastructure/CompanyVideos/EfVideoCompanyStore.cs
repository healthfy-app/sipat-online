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

    public async Task ChangeAsync(BulkVideoChange change, CancellationToken cancellationToken)
    {
        var videos = await db.PlatformCourseVideos.Where(video => change.VideoIds.Contains(video.Id)).Select(video => video.Id).ToListAsync(cancellationToken);
        var rows = await db.CompanyVideos.Where(row => videos.Contains(row.VideoId)).ToListAsync(cancellationToken);
        foreach (var row in rows)
            if (change.Remove.Contains(row.TenantId)) db.CompanyVideos.Remove(row);

        var kept = rows.Select(row => (row.VideoId, row.TenantId)).ToHashSet();
        foreach (var videoId in videos)
            foreach (var companyId in change.Add)
                if (kept.Add((videoId, companyId))) db.CompanyVideos.Add(new CompanyVideoEntity { VideoId = videoId, TenantId = companyId });
        await db.SaveChangesAsync(cancellationToken);
    }
}
