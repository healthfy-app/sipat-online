using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.CompanyVideos;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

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
        db.CompanyVideos.RemoveRange(rows.Where(row => change.Remove.Contains(row.TenantId)));
        db.CompanyVideos.AddRange(
            from videoId in videos
            from companyId in change.Add
            where !rows.Any(row => row.VideoId == videoId && row.TenantId == companyId)
            select new CompanyVideoEntity { VideoId = videoId, TenantId = companyId });
        await db.SaveChangesAsync(cancellationToken);
    }
}
