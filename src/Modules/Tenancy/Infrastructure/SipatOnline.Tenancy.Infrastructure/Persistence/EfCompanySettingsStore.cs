using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfCompanySettingsStore(PlatformDbContext db, TenantHostCache hostCache, CompanyAccessCache accessCache) : ICompanySettingsStore
{
    public Task<CompanySettings?> FindAsync(Guid companyId, CancellationToken cancellationToken) =>
        db.Tenants.AsNoTracking().Where(item => item.Id == companyId)
            .Select(item => new CompanySettings(item.Id, item.Key, (CompanyPlan)item.Plan, item.MaxPeople, item.Avatar3dDisabled, item.IsActive, item.IsDemo, item.CityCode,
                item.Contact, item.Address, item.DrawEnabled, item.AccessUntil, item.AwaitingApproval))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task SaveAsync(CompanySettings settings, CancellationToken cancellationToken)
    {
        var tenant = await db.Tenants.SingleAsync(item => item.Id == settings.Id, cancellationToken);
        var statusChanged = tenant.IsActive != settings.IsActive;
        var accessChanged = tenant.AccessUntil != settings.AccessUntil;
        tenant.Plan = (int)settings.Plan;
        tenant.MaxPeople = settings.MaxPeople;
        tenant.Avatar3dDisabled = settings.Avatar3dDisabled;
        tenant.DrawEnabled = settings.DrawEnabled;
        tenant.IsActive = settings.IsActive;
        tenant.IsDemo = settings.IsDemo;
        tenant.CityCode = settings.CityCode;
        tenant.Contact = settings.Contact;
        tenant.Address = settings.Address;
        tenant.AccessUntil = settings.AccessUntil;
        tenant.AwaitingApproval = settings.AwaitingApproval;
        // one save for the change and the audit written before it
        await db.SaveChangesAsync(cancellationToken);
        // a company turned off stops answering at once, and one turned on answers again
        if (statusChanged) hostCache.Forget(tenant.Key);
        // a new last day counts on this instance at once; another instance sees it within the cache lifetime
        if (accessChanged) accessCache.Forget(tenant.Id);
    }
}
