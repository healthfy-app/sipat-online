using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Learning.Application.CompanyVideos;

namespace SipatOnline.Learning.Infrastructure.CompanyVideos;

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
}
