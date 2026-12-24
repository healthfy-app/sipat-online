using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfRegistryStore(PlatformDbContext db, TimeProvider clock) : IRegistryStore
{
    public async Task<IReadOnlyList<RegistryEntry>> AllAsync(TenantId tenant, RegistryKind kind, CancellationToken cancellationToken) =>
        await db.CompanyList(tenant, kind).Select(row => new RegistryEntry(row.Id, row.Name, row.NameKey, row.IsActive)).ToListAsync(cancellationToken);

    public Task<RegistryEntry?> FindAsync(TenantId tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken) =>
        db.CompanyList(tenant, kind).Where(row => row.Id == id)
            .Select(row => new RegistryEntry(row.Id, row.Name, row.NameKey, row.IsActive)).SingleOrDefaultAsync(cancellationToken);

    public Task<bool> NameTakenAsync(TenantId tenant, RegistryKind kind, string nameKey, Guid exceptId, CancellationToken cancellationToken) =>
        db.CompanyList(tenant, kind).AnyAsync(row => row.NameKey == nameKey && row.Id != exceptId, cancellationToken);

    public async Task<bool> InUseAsync(TenantId tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken)
    {
        var (people, trainings) = (db.Users.OfCompany(tenant.Value), db.SipatEventTargets.OfCompany(tenant.Value));
        return kind == RegistryKind.Unit
            ? await people.AnyAsync(user => user.UnitId == id, cancellationToken) || await trainings.AnyAsync(target => target.UnitId == id, cancellationToken)
            : await people.AnyAsync(user => user.SectorId == id, cancellationToken) || await trainings.AnyAsync(target => target.SectorId == id, cancellationToken);
    }

    public Task<bool> AddAsync(TenantId tenant, RegistryKind kind, IReadOnlyCollection<RegistryEntry> entries, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        foreach (var entry in entries) db.AddToList(tenant, kind, entry, now);
        return SavedAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(TenantId tenant, RegistryKind kind, IReadOnlyCollection<RegistryEntry> entries, CancellationToken cancellationToken)
    {
        var changed = entries.ToDictionary(entry => entry.Id);
        var ids = changed.Keys.ToArray();
        foreach (var row in await db.CompanyList(tenant, kind).Where(row => ids.Contains(row.Id)).ToListAsync(cancellationToken)) row.Write(changed[row.Id]);
        return await SavedAsync(cancellationToken);
    }

    // the units' sectors and who coordinates go with it, by the keys of the tables
    public Task RemoveAsync(TenantId tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken) =>
        kind == RegistryKind.Unit
            ? db.CompanyUnits.OfCompany(tenant.Value).Where(unit => unit.Id == id).ExecuteDeleteAsync(cancellationToken)
            : db.CompanySectors.OfCompany(tenant.Value).Where(sector => sector.Id == id).ExecuteDeleteAsync(cancellationToken);

    private async Task<bool> SavedAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            return false;
        }
    }
}
