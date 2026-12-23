using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.CompanyVideos;

namespace SipatOnline.Learning.Infrastructure.CompanyVideos;

public sealed class EfCompanyVideoAccounts(PlatformDbContext db) : ICompanyVideoAccounts
{
    public Task<bool> HasAcceptedTermsAsync(Guid companyId, CancellationToken cancellationToken) =>
        db.Tenants.AsNoTracking().Where(company => company.Id == companyId)
            .Select(company => company.VideoTermsAcceptedAt != null).SingleAsync(cancellationToken);

    public async Task<bool> AcceptTermsAsync(Guid companyId, DateTimeOffset at, CancellationToken cancellationToken) =>
        await db.Tenants.Where(company => company.Id == companyId && company.VideoTermsAcceptedAt == null)
            .ExecuteUpdateAsync(set => set.SetProperty(company => company.VideoTermsAcceptedAt, at), cancellationToken) > 0;

    public async Task<CompanyVideoRoom> RoomAsync(Guid companyId, Guid? except, CancellationToken cancellationToken)
    {
        var used = await db.PlatformCourseVideos.AsNoTracking()
            .Where(video => video.OwnerTenantId == companyId && (except == null || video.Id != except))
            .SumAsync(video => (long?)video.SizeBytes, cancellationToken) ?? 0;
        var quota = await db.Tenants.AsNoTracking().Where(company => company.Id == companyId)
            .Select(company => company.VideoQuotaBytes).SingleAsync(cancellationToken);
        return new CompanyVideoRoom(used, CompanyVideoQuota.For(quota));
    }

    public async Task<bool> SetQuotaAsync(Guid companyId, long? bytes, CancellationToken cancellationToken) =>
        await db.Tenants.Where(company => company.Id == companyId)
            .ExecuteUpdateAsync(set => set.SetProperty(company => company.VideoQuotaBytes, bytes), cancellationToken) > 0;
}
