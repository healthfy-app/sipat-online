using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfCompanySettingsStore(PlatformDbContext db, TenantHostCache hostCache) : ICompanySettingsStore
{
    public Task<CompanySettings?> FindAsync(Guid companyId, CancellationToken cancellationToken) =>
        db.Tenants.AsNoTracking().Where(item => item.Id == companyId)
            .Select(item => new CompanySettings(item.Id, item.Key, (CompanyPlan)item.Plan, item.MaxPeople, item.Avatar3dDisabled, item.IsActive, item.IsDemo, item.CityCode,
                item.Contact, item.Address, item.DrawEnabled))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task SaveAsync(CompanySettings settings, CancellationToken cancellationToken)
    {
        var tenant = await db.Tenants.SingleAsync(item => item.Id == settings.Id, cancellationToken);
        var statusChanged = tenant.IsActive != settings.IsActive;
        tenant.Plan = (int)settings.Plan;
        tenant.MaxPeople = settings.MaxPeople;
        tenant.Avatar3dDisabled = settings.Avatar3dDisabled;
        tenant.DrawEnabled = settings.DrawEnabled;
        tenant.IsActive = settings.IsActive;
        tenant.IsDemo = settings.IsDemo;
        tenant.CityCode = settings.CityCode;
        tenant.Contact = settings.Contact;
        tenant.Address = settings.Address;
        // one save for the change and the audit written before it
        await db.SaveChangesAsync(cancellationToken);
        // a company turned off stops answering at once, and one turned on answers again
        if (statusChanged) hostCache.Forget(tenant.Key);
    }
}
