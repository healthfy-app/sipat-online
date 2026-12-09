using Microsoft.EntityFrameworkCore;
using Npgsql;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>The units and sectors found here stay tracked until the save, which also takes the links and the rules with it.</summary>
public sealed class EfRegistryStore(PlatformDbContext db) : IRegistryStore
{
    private readonly Dictionary<Guid, CompanyUnitEntity> units = [];
    private readonly Dictionary<Guid, CompanySectorEntity> sectors = [];

    public async Task<IReadOnlyList<RegistryEntry>> AllAsync(Guid tenant, RegistryKind kind, CancellationToken cancellationToken)
    {
        if (kind == RegistryKind.Unit)
        {
            var rows = await db.CompanyUnits.Where(item => item.TenantId == tenant).ToListAsync(cancellationToken);
            foreach (var row in rows) units[row.Id] = row;
            return rows.Select(row => new RegistryEntry(row.Id, row.Name, row.NameKey, row.IsActive)).ToArray();
        }

        var found = await db.CompanySectors.Where(item => item.TenantId == tenant).ToListAsync(cancellationToken);
        foreach (var row in found) sectors[row.Id] = row;
        return found.Select(row => new RegistryEntry(row.Id, row.Name, row.NameKey, row.IsActive)).ToArray();
    }

    public async Task<RegistryEntry?> FindAsync(Guid tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken)
    {
        if (kind == RegistryKind.Unit)
        {
            var unit = await db.CompanyUnits.SingleOrDefaultAsync(item => item.Id == id && item.TenantId == tenant, cancellationToken);
            if (unit is null) return null;
            units[id] = unit;
            return new RegistryEntry(unit.Id, unit.Name, unit.NameKey, unit.IsActive);
        }

        var sector = await db.CompanySectors.SingleOrDefaultAsync(item => item.Id == id && item.TenantId == tenant, cancellationToken);
        if (sector is null) return null;
        sectors[id] = sector;
        return new RegistryEntry(sector.Id, sector.Name, sector.NameKey, sector.IsActive);
    }

    public Task<bool> NameTakenAsync(Guid tenant, RegistryKind kind, string nameKey, Guid exceptId, CancellationToken cancellationToken) =>
        kind == RegistryKind.Unit
            ? db.CompanyUnits.AnyAsync(item => item.TenantId == tenant && item.NameKey == nameKey && item.Id != exceptId, cancellationToken)
            : db.CompanySectors.AnyAsync(item => item.TenantId == tenant && item.NameKey == nameKey && item.Id != exceptId, cancellationToken);

    public async Task<bool> InUseAsync(Guid tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken) =>
        kind == RegistryKind.Unit
            ? await db.Users.AnyAsync(user => user.TenantId == tenant && user.UnitId == id, cancellationToken) ||
              await db.SipatEventTargets.AnyAsync(target => target.UnitId == id, cancellationToken)
            : await db.Users.AnyAsync(user => user.TenantId == tenant && user.SectorId == id, cancellationToken) ||
              await db.SipatEventTargets.AnyAsync(target => target.SectorId == id, cancellationToken);

    public void Put(Guid tenant, RegistryKind kind, RegistryEntry entry, DateTimeOffset now)
    {
        if (kind == RegistryKind.Unit)
        {
            if (!units.TryGetValue(entry.Id, out var unit))
            {
                unit = new CompanyUnitEntity { Id = entry.Id, TenantId = tenant, CreatedAt = now };
                db.CompanyUnits.Add(unit);
                units[entry.Id] = unit;
            }

            (unit.Name, unit.NameKey, unit.IsActive) = (entry.Name, entry.NameKey, entry.IsActive);
            return;
        }

        if (!sectors.TryGetValue(entry.Id, out var sector))
        {
            sector = new CompanySectorEntity { Id = entry.Id, TenantId = tenant, CreatedAt = now };
            db.CompanySectors.Add(sector);
            sectors[entry.Id] = sector;
        }

        (sector.Name, sector.NameKey, sector.IsActive) = (entry.Name, entry.NameKey, entry.IsActive);
    }

    public void Remove(RegistryKind kind, Guid id)
    {
        if (kind == RegistryKind.Unit) db.Remove(units[id]);
        else db.Remove(sectors[id]);
    }

    public async Task<IReadOnlyList<Guid>> CoordinatorsOfAsync(Guid tenant, Guid unitId, CancellationToken cancellationToken) =>
        await db.UnitCoordinators.AsNoTracking().Where(row => row.UnitId == unitId && row.TenantId == tenant).Select(row => row.UserId).ToListAsync(cancellationToken);

    public async Task<bool> SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // nothing was saved, and nothing stays to be saved by mistake later
            db.ChangeTracker.Clear();
            return false;
        }
    }
}
