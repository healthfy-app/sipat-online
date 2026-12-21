using Microsoft.EntityFrameworkCore;
using Npgsql;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Partners;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>
/// The company's settings, read whole and saved by what changed. The store keeps what it gave out in this request, and a save
/// writes only the fields that differ from it: the payment notice that renews the access and the operator who turns the draw
/// on, at the same moment, each keep their change, instead of the last one putting back the other's field as it read it.
/// </summary>
public sealed class EfCompanySettingsStore(PlatformDbContext db, TenantHostCache hostCache, CompanyAccessCache accessCache) : ICompanySettingsStore
{
    private readonly Dictionary<Guid, CompanySettings> given = [];

    public async Task<CompanySettings?> FindAsync(Guid companyId, CancellationToken cancellationToken)
    {
        var found = await db.Tenants.AsNoTracking().Where(item => item.Id == companyId)
            .Select(item => new CompanySettings(item.Id, item.Key, (CompanyPlan)item.Plan, item.MaxPeople, item.Avatar3dDisabled, item.IsActive, item.IsDemo, item.CityCode,
                item.Contact, item.Address, item.DrawEnabled, item.AccessUntil, item.AwaitingApproval))
            .SingleOrDefaultAsync(cancellationToken);
        if (found is not null) given[found.Id] = found;
        return found;
    }

    public async Task<Result<bool>> SaveBornAsync(CompanySettings settings, CancellationToken cancellationToken)
    {
        try
        {
            await SaveAsync(settings, cancellationToken);
            return Result<bool>.Success(true);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_Tenants_PartnerDemo"
        })
        {
            // the partner already has its demonstration: the caller's transaction is undone, nothing of this one is kept
            foreach (var entry in exception.Entries) entry.State = EntityState.Detached;
            return Result<bool>.Failure(PartnerErrors.DemoExists);
        }
    }

    public async Task SaveAsync(CompanySettings settings, CancellationToken cancellationToken)
    {
        var tenant = await db.Tenants.SingleAsync(item => item.Id == settings.Id, cancellationToken);
        var before = given.GetValueOrDefault(settings.Id);
        bool Changed<T>(Func<CompanySettings, T> field) => before is null || !EqualityComparer<T>.Default.Equals(field(before), field(settings));

        var statusChanged = Changed(item => item.IsActive) && tenant.IsActive != settings.IsActive;
        var accessChanged = Changed(item => item.AccessUntil) && tenant.AccessUntil != settings.AccessUntil;
        if (Changed(item => item.Plan)) tenant.Plan = (int)settings.Plan;
        if (Changed(item => item.MaxPeople)) tenant.MaxPeople = settings.MaxPeople;
        if (Changed(item => item.Avatar3dDisabled)) tenant.Avatar3dDisabled = settings.Avatar3dDisabled;
        if (Changed(item => item.DrawEnabled)) tenant.DrawEnabled = settings.DrawEnabled;
        if (Changed(item => item.IsActive)) tenant.IsActive = settings.IsActive;
        if (Changed(item => item.IsDemo)) tenant.IsDemo = settings.IsDemo;
        if (Changed(item => item.CityCode)) tenant.CityCode = settings.CityCode;
        if (Changed(item => item.Contact)) tenant.Contact = settings.Contact;
        if (Changed(item => item.Address)) tenant.Address = settings.Address;
        if (Changed(item => item.AccessUntil)) tenant.AccessUntil = settings.AccessUntil;
        if (Changed(item => item.AwaitingApproval)) tenant.AwaitingApproval = settings.AwaitingApproval;
        // one save for the change and the audit written before it; EF sends only the columns set to a new value
        await db.SaveChangesAsync(cancellationToken);
        given[settings.Id] = settings;
        // a company turned off stops answering at once, and one turned on answers again
        if (statusChanged) hostCache.Forget(tenant.Key);
        // a new last day counts on this instance at once; another instance sees it within the cache lifetime
        if (accessChanged) accessCache.Forget(tenant.Id);
    }
}
