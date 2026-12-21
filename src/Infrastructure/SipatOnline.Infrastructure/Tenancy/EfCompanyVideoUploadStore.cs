using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Infrastructure.Tenancy;

public sealed class EfCompanyVideoUploadStore(PlatformDbContext db) : ICompanyVideoUploadStore
{
    public async Task RecordAsync(Guid videoId, Guid companyId, DateTimeOffset startedAt, CancellationToken ct)
    {
        db.CompanyVideoUploads.Add(new CompanyVideoUploadEntity { VideoId = videoId, TenantId = companyId, StartedAt = startedAt });
        await db.SaveChangesAsync(ct);
    }

    public Task<bool> IsOfAsync(Guid videoId, Guid companyId, CancellationToken ct) =>
        db.CompanyVideoUploads.AsNoTracking().OfCompany(companyId).AnyAsync(item => item.VideoId == videoId, ct);

    public Task ForgetAsync(Guid videoId, CancellationToken ct) =>
        db.CompanyVideoUploads.Where(item => item.VideoId == videoId).ExecuteDeleteAsync(ct);

    public async Task<CompanyVideoRoom> RoomAsync(Guid companyId, Guid except, CancellationToken ct)
    {
        var used = await db.PlatformCourseVideos.AsNoTracking()
            .Where(video => video.OwnerTenantId == companyId && video.Id != except)
            .SumAsync(video => (long?)video.SizeBytes, ct) ?? 0;
        var quota = await db.Tenants.AsNoTracking().Where(company => company.Id == companyId)
            .Select(company => company.VideoQuotaBytes).SingleAsync(ct);
        return new CompanyVideoRoom(used, quota);
    }
}
