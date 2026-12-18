using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfCompanyAccessReader(PlatformDbContext db, ITenantContext tenantContext, CompanyAccessCache cache) : ICompanyAccessReader
{
    public Task<CompanyAccess> GetAsync(Guid tenantId, CancellationToken cancellationToken) =>
        cache.GetAsync(tenantId, async token =>
        {
            var until = await db.Tenants.AsNoTracking().Where(item => item.Id == tenantId).Select(item => item.AccessUntil).SingleOrDefaultAsync(token);
            return until is { } day ? new CompanyAccess(day) : CompanyAccess.Open;
        }, cancellationToken);

    public async Task<CompanyAccess> CurrentAsync(CancellationToken cancellationToken) =>
        tenantContext.CurrentTenantId is { IsEmpty: false } tenant ? await GetAsync(tenant.Value, cancellationToken) : CompanyAccess.Open;

    public async Task<string> NameAsync(Guid tenantId, CancellationToken cancellationToken) =>
        await db.Tenants.AsNoTracking().Where(item => item.Id == tenantId).Select(item => item.Name).SingleOrDefaultAsync(cancellationToken) ?? string.Empty;
}
