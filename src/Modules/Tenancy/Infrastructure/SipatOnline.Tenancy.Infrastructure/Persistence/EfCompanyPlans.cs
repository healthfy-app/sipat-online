using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfCompanyPlans(PlatformDbContext db, ITenantContext tenantContext) : ICompanyPlans
{
    public async Task<CompanyPlan> GetAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var plan = await db.Tenants.AsNoTracking().Where(item => item.Id == tenantId).Select(item => (int?)item.Plan).SingleOrDefaultAsync(cancellationToken);
        return plan is { } value && Enum.IsDefined(typeof(CompanyPlan), value) ? (CompanyPlan)value : CompanyPlan.Bronze;
    }

    public async Task<CompanyPlan> CurrentAsync(CancellationToken cancellationToken) =>
        tenantContext.CurrentTenantId is { IsEmpty: false } tenant ? await GetAsync(tenant.Value, cancellationToken) : CompanyPlan.Bronze;

    public async Task<CompanyCapabilities> CapabilitiesAsync(CancellationToken cancellationToken) =>
        CompanyCapabilities.For(await CurrentAsync(cancellationToken));
}
