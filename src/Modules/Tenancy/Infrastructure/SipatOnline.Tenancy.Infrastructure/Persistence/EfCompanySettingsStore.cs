using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>
/// The company's settings, read whole and saved by what changed. The store keeps what it gave out in this request, and a save
/// writes only the fields that differ from it: the payment notice that renews the access and the operator who turns the draw
/// on, at the same moment, each keep their change, instead of the last one putting back the other's field as it read it.
/// </summary>
public sealed class EfCompanySettingsStore(
    PlatformDbContext db, TenantHostCache hostCache, CompanyAccessCache accessCache, AfterCommit afterCommit) : ICompanySettingsStore
{
    private readonly Dictionary<Guid, CompanySettings> given = [];

    public async Task<CompanySettings?> FindAsync(Guid companyId, CancellationToken cancellationToken)
    {
        var found = await db.Tenants.AsNoTracking().Where(item => item.Id == companyId)
            .Select(item => new CompanySettings(item.Id, item.Key, CompanyCapabilities.PlanOf(item.Plan), item.MaxPeople, item.Avatar3dDisabled, item.IsActive, item.IsDemo, item.CityCode,
                item.Contact, item.Address, item.DrawEnabled, item.AccessUntil, item.AwaitingApproval))
            .SingleOrDefaultAsync(cancellationToken);
        if (found is not null) given[found.Id] = found;
        return found;
    }

    public async Task<CompanySettings?> HoldAsync(Guid companyId, CancellationToken cancellationToken)
    {
        await db.Database.ExecuteSqlInterpolatedAsync($"""SELECT 1 FROM tenancy."Tenants" WHERE "Id" = {companyId} FOR NO KEY UPDATE""", cancellationToken);
        return await FindAsync(companyId, cancellationToken);
    }

    public Task<Result<Done>> TrySaveAsync(CompanySettings settings, CancellationToken cancellationToken) =>
        PartnerDemoIndex.SaveAsync(() => SaveAsync(settings, cancellationToken));

    public async Task SaveAsync(CompanySettings settings, CancellationToken cancellationToken)
    {
        var (id, before) = (settings.Id, given.GetValueOrDefault(settings.Id));
        if (settings == before) return;
        bool Changed<T>(Func<CompanySettings, T> field) => before is null || !EqualityComparer<T>.Default.Equals(field(before), field(settings));

        // one update, sent on its own: the row holds the company's pictures, and none is read to change a number
        var kept = await db.Tenants.Where(item => item.Id == id).ExecuteUpdateAsync(set =>
        {
            if (Changed(item => item.Key)) set.SetProperty(item => item.Key, settings.Key);
            if (Changed(item => item.Plan)) set.SetProperty(item => item.Plan, (int)settings.Plan);
            if (Changed(item => item.MaxPeople)) set.SetProperty(item => item.MaxPeople, settings.MaxPeople);
            if (Changed(item => item.Avatar3dDisabled)) set.SetProperty(item => item.Avatar3dDisabled, settings.Avatar3dDisabled);
            if (Changed(item => item.DrawEnabled)) set.SetProperty(item => item.DrawEnabled, settings.DrawEnabled);
            if (Changed(item => item.IsActive)) set.SetProperty(item => item.IsActive, settings.IsActive);
            if (Changed(item => item.IsDemo)) set.SetProperty(item => item.IsDemo, settings.IsDemo);
            if (Changed(item => item.CityCode)) set.SetProperty(item => item.CityCode, settings.CityCode);
            if (Changed(item => item.Contact)) set.SetProperty(item => item.Contact, settings.Contact);
            if (Changed(item => item.Address)) set.SetProperty(item => item.Address, settings.Address);
            if (Changed(item => item.AccessUntil)) set.SetProperty(item => item.AccessUntil, settings.AccessUntil);
            if (Changed(item => item.AwaitingApproval)) set.SetProperty(item => item.AwaitingApproval, settings.AwaitingApproval);
        }, cancellationToken);
        if (kept == 0) throw new InvalidOperationException($"The company {id:D} was read and is not there any more.");

        given[id] = settings;
        // a company turned off stops answering at once, one turned on answers again, and an address given back is nobody's
        if (Changed(item => (item.Key, item.IsActive)))
        {
            afterCommit.Run(() => hostCache.Forget(settings.Key));
            if (before is not null) afterCommit.Run(() => hostCache.Forget(before.Key));
        }

        // a new last day counts on this instance at once; another instance sees it within the cache lifetime
        if (Changed(item => item.AccessUntil)) afterCommit.Run(() => accessCache.Forget(id));
    }
}
