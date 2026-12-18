using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>The date and the name come in one read, kept together in the cache: a refusal at midnight asks the database nothing.</summary>
public sealed class EfCompanyAccessReader(PlatformDbContext db, ITenantContext tenantContext, CompanyAccessCache cache) : ICompanyAccessReader
{
    public async Task<CompanyAccess> GetAsync(Guid tenantId, CancellationToken cancellationToken) =>
        (await CachedAsync(tenantId, cancellationToken)).Access;

    public async Task<CompanyAccess> CurrentAsync(CancellationToken cancellationToken) =>
        tenantContext.CurrentTenantId is { IsEmpty: false } tenant ? await GetAsync(tenant.Value, cancellationToken) : CompanyAccess.Open;

    public async Task<string> NameAsync(Guid tenantId, CancellationToken cancellationToken) =>
        (await CachedAsync(tenantId, cancellationToken)).Name;

    private Task<CachedCompanyAccess> CachedAsync(Guid tenantId, CancellationToken cancellationToken) =>
        cache.GetAsync(tenantId, async token =>
        {
            var company = await db.Tenants.AsNoTracking().Where(item => item.Id == tenantId)
                .Select(item => new { item.AccessUntil, item.Name }).SingleOrDefaultAsync(token);
            return new CachedCompanyAccess(company?.AccessUntil is { } day ? new CompanyAccess(day) : CompanyAccess.Open, company?.Name ?? string.Empty);
        }, cancellationToken);
}
