using Microsoft.EntityFrameworkCore;
using Npgsql;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Infrastructure.Identity;

/// <summary><c>PeopleCount</c>: the collaborators with access that are in it.</summary>
public sealed record RegistryItem(Guid Id, string Name, bool IsActive, int PeopleCount);

public sealed record ProfileRules(bool RequireRegistration, bool RequireEmail, bool RequirePhone, bool RequireUnit, bool RequireSector);

/// <summary>A sector that exists inside a unit, and how many people of that unit are in it.</summary>
public sealed record UnitSector(Guid UnitId, Guid SectorId, int PeopleCount);

/// <summary>Someone who coordinates a unit.</summary>
public sealed record UnitCoordinatorName(Guid UnitId, Guid UserId, string Name);

public sealed record CompanyRegistry(IReadOnlyList<RegistryItem> Units, IReadOnlyList<RegistryItem> Sectors, ProfileRules Rules, IReadOnlyList<UnitSector> UnitSectors,
    // how many participants the company may have, as it was sold; null is no limit
    int? MaxPeople = null,
    // the collaborators with access, and how many of them are of no unit (none while the company has no unit in use)
    int People = 0, int Unplaced = 0,
    // who coordinates each unit; only for who reaches the whole company
    IReadOnlyList<UnitCoordinatorName>? Coordinators = null);

public enum RegistryKind { Unit, Sector }

/// <summary><c>Deleted</c> false: the item was in use, so it was only put away.</summary>
public sealed record RegistryRemoval(bool Deleted);

/// <summary>
/// The units and sectors of a company and which optional profile fields it requires of a new participant.
/// Items are only ever added, renamed or deactivated: there is no delete, and the people keep what they have.
/// </summary>
public sealed class CompanyRegistryService(
    PlatformDbContext db,
    ITenantContext tenantContext,
    ICurrentActor actor,
    ICompanyReach companyReach,
    IAuditTrail audit,
    TimeProvider clock)
{
    private const int MaximumNameLength = 100;

    private static readonly ProfileRules NoRules = new(false, false, false, false, false);

    public async Task<Result<CompanyRegistry>> GetAsync(CancellationToken token)
    {
        if (!TryGetTenant(out var tenant)) return Failure<CompanyRegistry>("tenant.context.required", "Não foi possível identificar a empresa.");
        return (await companyReach.CurrentAsync(token)).Manages
            ? Result<CompanyRegistry>.Success(await LoadAsync(tenant, token))
            : Failure<CompanyRegistry>("identity.forbidden", "Você não tem permissão para consultar as listas da empresa.");
    }

    public async Task<Result<CompanyRegistry>> AddAsync(RegistryKind kind, IReadOnlyList<string> names, CancellationToken token)
    {
        var guard = await CompanyAsync(token);
        if (!guard.IsSuccess) return Result<CompanyRegistry>.Failure(guard.Error);
        var tenant = guard.Value;

        var wanted = new List<(string Name, string Key)>();
        foreach (var raw in names ?? [])
        {
            var name = Normalize(raw);
            if (name.Length == 0) continue;
            if (name.Length > MaximumNameLength) return NameTooLong<CompanyRegistry>();
            wanted.Add((name, ProfileText.CatalogKey(name)));
        }

        var now = clock.GetUtcNow();
        var existing = (await KeysAsync(kind, tenant, token)).ToHashSet();
        var added = 0;
        foreach (var (name, key) in wanted)
        {
            if (!existing.Add(key)) continue;
            if (kind == RegistryKind.Unit)
                db.CompanyUnits.Add(new CompanyUnitEntity { Id = Guid.NewGuid(), TenantId = tenant, Name = name, NameKey = key, IsActive = true, CreatedAt = now });
            else
                db.CompanySectors.Add(new CompanySectorEntity { Id = Guid.NewGuid(), TenantId = tenant, Name = name, NameKey = key, IsActive = true, CreatedAt = now });
            added++;
        }

        if (added > 0)
        {
            // the audit goes in the same save as the change: written after it, it would never be saved
            await WriteAuditAsync(kind == RegistryKind.Unit ? "identity.registry.unit_added" : "identity.registry.sector_added", kind, tenant.ToString("D"), token);
            try
            {
                await db.SaveChangesAsync(token);
            }
            catch (DbUpdateException exception) when (IsUniqueViolation(exception))
            {
                // someone pasted the same name at the same time; nothing was saved, the caller can try again
                db.ChangeTracker.Clear();
                return Failure<CompanyRegistry>("registry.name.duplicate", "Já existe um item com esse nome.");
            }
        }

        return Result<CompanyRegistry>.Success(await LoadAsync(tenant, token));
    }

    public async Task<Result<RegistryItem>> UpdateAsync(RegistryKind kind, Guid id, string? name, bool? isActive, CancellationToken token)
    {
        var guard = await CompanyAsync(token);
        if (!guard.IsSuccess) return Result<RegistryItem>.Failure(guard.Error);
        var tenant = guard.Value;

        var newName = name is null ? null : Normalize(name);
        if (newName is not null && (newName.Length == 0 || newName.Length > MaximumNameLength))
            return Failure<RegistryItem>("registry.name.invalid", "O nome deve ter até 100 caracteres.");

        var newKey = newName is null ? null : ProfileText.CatalogKey(newName);
        if (kind == RegistryKind.Unit)
        {
            var unit = await db.CompanyUnits.SingleOrDefaultAsync(item => item.Id == id && item.TenantId == tenant, token);
            if (unit is null) return NotFound();
            if (newKey is not null && await db.CompanyUnits.AnyAsync(item => item.TenantId == tenant && item.NameKey == newKey && item.Id != id, token))
                return Duplicate();
            if (newName is not null) { unit.Name = newName; unit.NameKey = newKey!; }
            if (isActive is not null) unit.IsActive = isActive.Value;
            var failed = await SaveAsync(unit, "identity.registry.unit_updated", kind, id, token);
            if (failed is not null) return failed;
            return Result<RegistryItem>.Success(new RegistryItem(unit.Id, unit.Name, unit.IsActive,
                await Participants(tenant).CountAsync(user => user.UnitId == id, token)));
        }

        var sector = await db.CompanySectors.SingleOrDefaultAsync(item => item.Id == id && item.TenantId == tenant, token);
        if (sector is null) return NotFound();
        if (newKey is not null && await db.CompanySectors.AnyAsync(item => item.TenantId == tenant && item.NameKey == newKey && item.Id != id, token))
            return Duplicate();
        if (newName is not null) { sector.Name = newName; sector.NameKey = newKey!; }
        if (isActive is not null) sector.IsActive = isActive.Value;
        var sectorFailed = await SaveAsync(sector, "identity.registry.sector_updated", kind, id, token);
        if (sectorFailed is not null) return sectorFailed;
        return Result<RegistryItem>.Success(new RegistryItem(sector.Id, sector.Name, sector.IsActive,
            await Participants(tenant).CountAsync(user => user.SectorId == id, token)));
    }

    /// <summary>
    /// Takes a unit or sector off the company's list. One nobody has and no training is for is deleted; one in use is only
    /// put away: it stops being offered, and the people and trainings that have it keep it.
    /// </summary>
    public async Task<Result<RegistryRemoval>> RemoveAsync(RegistryKind kind, Guid id, CancellationToken token)
    {
        var guard = await CompanyAsync(token);
        if (!guard.IsSuccess) return Result<RegistryRemoval>.Failure(guard.Error);
        var tenant = guard.Value;

        var isUnit = kind == RegistryKind.Unit;
        object? item = isUnit
            ? await db.CompanyUnits.SingleOrDefaultAsync(unit => unit.Id == id && unit.TenantId == tenant, token)
            : await db.CompanySectors.SingleOrDefaultAsync(sector => sector.Id == id && sector.TenantId == tenant, token);
        if (item is null) return Failure<RegistryRemoval>("registry.not_found", "O item não foi encontrado.");

        var inUse = isUnit
            ? await db.Users.AnyAsync(user => user.TenantId == tenant && user.UnitId == id, token) ||
              await db.SipatEventTargets.AnyAsync(target => target.UnitId == id, token)
            : await db.Users.AnyAsync(user => user.TenantId == tenant && user.SectorId == id, token) ||
              await db.SipatEventTargets.AnyAsync(target => target.SectorId == id, token);
        if (inUse)
        {
            if (item is CompanyUnitEntity unit) unit.IsActive = false;
            else ((CompanySectorEntity)item).IsActive = false;
        }
        else
        {
            db.Remove(item);
            // whoever coordinated a unit that is gone does not any more, and the history says it
            foreach (var coordinator in isUnit ? await db.UnitCoordinators.AsNoTracking().Where(row => row.UnitId == id && row.TenantId == tenant).Select(row => row.UserId).ToListAsync(token) : [])
                await audit.WriteAsync(new AuditRecord(actor.UserId ?? "system", tenantContext.CurrentTenantId, SipatOnline.Identity.Application.Users.UserAuditActions.CoordinationRemoved, "user", $"{coordinator:D}:{id:D}", clock.GetUtcNow()), token);
        }

        // the audit goes in the same save as the change
        await WriteAuditAsync(isUnit ? "identity.registry.unit_removed" : "identity.registry.sector_removed", kind, id.ToString("D"), token);
        await db.SaveChangesAsync(token);
        return Result<RegistryRemoval>.Success(new RegistryRemoval(!inUse));
    }

    /// <summary>
    /// Makes sectors inside a unit. A name the company already has (in another unit, or put away) is that same sector,
    /// brought into this unit; a new name is a new sector of the company.
    /// </summary>
    public async Task<Result<CompanyRegistry>> AddUnitSectorsAsync(Guid unitId, IReadOnlyList<string>? names, CancellationToken token)
    {
        var guard = await UnitAsync(unitId, token);
        if (!guard.IsSuccess) return Result<CompanyRegistry>.Failure(guard.Error);
        var tenant = guard.Value;
        if (!await db.CompanyUnits.AnyAsync(unit => unit.Id == unitId && unit.TenantId == tenant, token))
            return Failure<CompanyRegistry>("registry.not_found", "O item não foi encontrado.");

        var sectors = await db.CompanySectors.Where(sector => sector.TenantId == tenant).ToListAsync(token);
        var linked = (await db.CompanyUnitSectors.Where(link => link.UnitId == unitId).Select(link => link.SectorId).ToListAsync(token)).ToHashSet();
        var now = clock.GetUtcNow();
        var changed = false;
        foreach (var raw in names ?? [])
        {
            var name = Normalize(raw);
            if (name.Length == 0) continue;
            if (name.Length > MaximumNameLength) return NameTooLong<CompanyRegistry>();
            var key = ProfileText.CatalogKey(name);
            var sector = sectors.FirstOrDefault(item => item.NameKey == key);
            if (sector is null)
            {
                sector = new CompanySectorEntity { Id = Guid.NewGuid(), TenantId = tenant, Name = name, NameKey = key, IsActive = true, CreatedAt = now };
                db.CompanySectors.Add(sector);
                sectors.Add(sector);
                changed = true;
            }
            else if (!sector.IsActive)
            {
                // a name put away is put away for every unit: it is not a unit's to bring back
                if (!(await companyReach.CurrentAsync(token)).WholeCompany)
                    return Failure<CompanyRegistry>("registry.sector.inactive", $"O setor {sector.Name} está desativado na empresa. Peça ao administrador para reativar.");
                sector.IsActive = true;
                changed = true;
            }

            if (!linked.Add(sector.Id)) continue;
            db.CompanyUnitSectors.Add(new CompanyUnitSectorEntity { UnitId = unitId, SectorId = sector.Id, TenantId = tenant });
            changed = true;
        }

        if (changed)
        {
            await WriteAuditAsync("identity.registry.unit_sector_added", RegistryKind.Unit, unitId.ToString("D"), token);
            try
            {
                await db.SaveChangesAsync(token);
            }
            catch (DbUpdateException exception) when (IsUniqueViolation(exception))
            {
                // someone added the same name at the same time; nothing was saved, the caller can try again
                db.ChangeTracker.Clear();
                return Failure<CompanyRegistry>("registry.name.duplicate", "Já existe um item com esse nome.");
            }
        }

        return Result<CompanyRegistry>.Success(await LoadAsync(tenant, token));
    }

    /// <summary>
    /// Takes a sector out of a unit. It stays in the company's list and in the other units. While someone of the unit
    /// is in it, it cannot leave: those people would be in a sector their unit does not have.
    /// </summary>
    public async Task<Result<CompanyRegistry>> RemoveUnitSectorAsync(Guid unitId, Guid sectorId, CancellationToken token)
    {
        var guard = await UnitAsync(unitId, token);
        if (!guard.IsSuccess) return Result<CompanyRegistry>.Failure(guard.Error);
        var tenant = guard.Value;
        var link = await db.CompanyUnitSectors.SingleOrDefaultAsync(item => item.UnitId == unitId && item.SectorId == sectorId && item.TenantId == tenant, token);
        if (link is null) return Failure<CompanyRegistry>("registry.not_found", "O item não foi encontrado.");
        var inIt = await db.Users.CountAsync(user => user.TenantId == tenant && user.UnitId == unitId && user.SectorId == sectorId, token);
        if (inIt > 0)
            return Failure<CompanyRegistry>("registry.unit_sector.in_use",
                inIt == 1 ? "1 pessoa desta unidade está neste setor. Mude o setor dela antes." : $"{inIt} pessoas desta unidade estão neste setor. Mude o setor delas antes.");

        db.CompanyUnitSectors.Remove(link);
        await WriteAuditAsync("identity.registry.unit_sector_removed", RegistryKind.Unit, unitId.ToString("D"), token);
        await db.SaveChangesAsync(token);
        return Result<CompanyRegistry>.Success(await LoadAsync(tenant, token));
    }

    /// <summary>
    /// Wherever a person is in a unit and a sector, that sector is one of that unit. Called after people are placed (one
    /// by one, in bulk, by the sheet), so the lists follow where the people really are.
    /// </summary>
    public static async Task LinkPlacedAsync(PlatformDbContext db, Guid tenantId, CancellationToken token)
    {
        var pairs = await db.Users.AsNoTracking()
            .Where(user => user.TenantId == tenantId && user.UnitId != null && user.SectorId != null)
            .Select(user => new { UnitId = user.UnitId!.Value, SectorId = user.SectorId!.Value })
            .Distinct()
            .ToListAsync(token);
        if (pairs.Count == 0) return;
        var known = (await db.CompanyUnitSectors.AsNoTracking().Where(link => link.TenantId == tenantId)
            .Select(link => new { link.UnitId, link.SectorId }).ToListAsync(token))
            .Select(link => (link.UnitId, link.SectorId)).ToHashSet();
        var missing = pairs.Where(pair => !known.Contains((pair.UnitId, pair.SectorId))).ToArray();
        if (missing.Length == 0) return;
        db.CompanyUnitSectors.AddRange(missing.Select(pair => new CompanyUnitSectorEntity { UnitId = pair.UnitId, SectorId = pair.SectorId, TenantId = tenantId }));
        await db.SaveChangesAsync(token);
    }

    public async Task<Result<ProfileRules>> SaveRulesAsync(ProfileRules rules, CancellationToken token)
    {
        var guard = await CompanyAsync(token);
        if (!guard.IsSuccess) return Result<ProfileRules>.Failure(guard.Error);
        var tenant = guard.Value;

        var row = await db.CompanyProfileRules.SingleOrDefaultAsync(item => item.TenantId == tenant, token);
        if (row is null)
        {
            row = new CompanyProfileRulesEntity { TenantId = tenant };
            db.CompanyProfileRules.Add(row);
        }

        row.RequireRegistration = rules.RequireRegistration;
        row.RequireEmail = rules.RequireEmail;
        row.RequirePhone = rules.RequirePhone;
        row.RequireUnit = rules.RequireUnit;
        row.RequireSector = rules.RequireSector;
        if (db.ChangeTracker.HasChanges())
        {
            await WriteAuditAsync("identity.registry.rules_changed", null, tenant.ToString("D"), token);
            await db.SaveChangesAsync(token);
        }

        return Result<ProfileRules>.Success(rules);
    }

    /// <summary>
    /// No participant field is required any more: a person who has a registration, an e-mail, a phone, a unit or a
    /// sector keeps it, and one who has not is never held back for it. What a company once marked stays stored, unused.
    /// </summary>
    public Task<ProfileRules> GetRulesAsync(Guid tenantId, CancellationToken token) => Task.FromResult(NoRules);

    /// <summary>The lists of the company; a coordinator's are only of their units, with the sectors those have and the people of them.</summary>
    private async Task<CompanyRegistry> LoadAsync(Guid tenant, CancellationToken token)
    {
        var reach = await companyReach.CurrentAsync(token);
        var reached = reach.Units?.ToArray();
        var people = Participants(tenant).Within(reach.Narrow(PeopleScope.Everyone));
        var links = await db.CompanyUnitSectors.AsNoTracking().Where(link => link.TenantId == tenant && (reached == null || reached.Contains(link.UnitId))).ToListAsync(token);
        var linked = links.Select(link => link.SectorId).Distinct().ToArray();
        var units = await db.CompanyUnits.AsNoTracking().Where(item => item.TenantId == tenant && (reached == null || reached.Contains(item.Id)))
            .OrderBy(item => item.Name)
            .Select(item => new RegistryItem(item.Id, item.Name, item.IsActive, people.Count(user => user.UnitId == item.Id)))
            .ToListAsync(token);
        var sectors = await db.CompanySectors.AsNoTracking().Where(item => item.TenantId == tenant && (reached == null || linked.Contains(item.Id)))
            .OrderBy(item => item.Name)
            .Select(item => new RegistryItem(item.Id, item.Name, item.IsActive, people.Count(user => user.SectorId == item.Id)))
            .ToListAsync(token);
        var pairs = await people.Where(user => user.UnitId != null && user.SectorId != null)
            .GroupBy(user => new { user.UnitId, user.SectorId })
            .Select(group => new { group.Key.UnitId, group.Key.SectorId, Count = group.Count() })
            .ToListAsync(token);
        var unitSectors = links
            .Select(link => new UnitSector(link.UnitId, link.SectorId,
                pairs.FirstOrDefault(pair => pair.UnitId == link.UnitId && pair.SectorId == link.SectorId)?.Count ?? 0))
            .ToArray();
        var unplaced = reach.WholeCompany && units.Any(unit => unit.IsActive) ? await people.CountAsync(user => user.UnitId == null, token) : 0;
        return new CompanyRegistry(units, sectors, await GetRulesAsync(tenant, token), unitSectors,
            // how many the company hired is the company's to know
            reach.WholeCompany ? await db.Tenants.AsNoTracking().Where(item => item.Id == tenant).Select(item => item.MaxPeople).SingleOrDefaultAsync(token) : null,
            await people.CountAsync(token), unplaced, reach.WholeCompany ? await CoordinatorsAsync(tenant, token) : null);
    }

    /// <summary>The collaborators of the company with access: the same people its lists show. Who was taken out is not counted.</summary>
    private IQueryable<PlatformIdentityUser> Participants(Guid tenant) => db.People(tenant).AsNoTracking().Where(user => user.IsActive);

    private async Task<IReadOnlyList<UnitCoordinatorName>> CoordinatorsAsync(Guid tenant, CancellationToken token) =>
        await (from item in db.UnitCoordinators.AsNoTracking()
               join user in db.Users.AsNoTracking() on item.UserId equals user.Id
               where item.TenantId == tenant
               orderby user.DisplayName
               select new UnitCoordinatorName(item.UnitId, user.Id, user.DisplayName)).ToListAsync(token);

    private async Task<List<string>> KeysAsync(RegistryKind kind, Guid tenant, CancellationToken token) =>
        kind == RegistryKind.Unit
            ? await db.CompanyUnits.Where(item => item.TenantId == tenant).Select(item => item.NameKey).ToListAsync(token)
            : await db.CompanySectors.Where(item => item.TenantId == tenant).Select(item => item.NameKey).ToListAsync(token);

    /// <summary>Saves an item with its audit in the same save; an update that changed nothing saves and audits nothing.</summary>
    private async Task<Result<RegistryItem>?> SaveAsync(object tracked, string auditAction, RegistryKind kind, Guid id, CancellationToken token)
    {
        if (db.Entry(tracked).State != EntityState.Modified) return null;
        await WriteAuditAsync(auditAction, kind, id.ToString("D"), token);
        try
        {
            await db.SaveChangesAsync(token);
            return null;
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            // neither the item nor its audit stays tracked
            db.ChangeTracker.Clear();
            return Duplicate();
        }
    }

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    private static string Normalize(string? value) =>
        string.Join(' ', (value ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private bool TryGetTenant(out Guid tenant)
    {
        if (tenantContext.CurrentTenantId is { IsEmpty: false } current)
        {
            tenant = current.Value;
            return true;
        }

        tenant = Guid.Empty;
        return false;
    }

    /// <summary>The lists are the whole company's: only who reaches all of it changes them.</summary>
    private async Task<Result<Guid>> CompanyAsync(CancellationToken token) =>
        !(await companyReach.CurrentAsync(token)).WholeCompany ? Failure<Guid>("identity.forbidden", "Só o administrador altera as listas da empresa.")
            : TryGetTenant(out var tenant) ? Result<Guid>.Success(tenant)
            : Failure<Guid>("tenant.context.required", "Não foi possível identificar a empresa.");

    /// <summary>What is inside a unit is also its coordinators'; another unit is as if it did not exist.</summary>
    private async Task<Result<Guid>> UnitAsync(Guid unitId, CancellationToken token)
    {
        var reach = await companyReach.CurrentAsync(token);
        return !reach.Manages ? Failure<Guid>("identity.forbidden", "Você não tem permissão para alterar as listas da empresa.")
            : !reach.Covers(unitId) ? Failure<Guid>("registry.not_found", "O item não foi encontrado.")
            : TryGetTenant(out var tenant) ? Result<Guid>.Success(tenant)
            : Failure<Guid>("tenant.context.required", "Não foi possível identificar a empresa.");
    }

    private Task WriteAuditAsync(string action, RegistryKind? kind, string subjectId, CancellationToken token) =>
        audit.WriteAsync(new AuditRecord(actor.UserId ?? "system", tenantContext.CurrentTenantId, action,
            kind is null ? "registry" : kind == RegistryKind.Unit ? "company_unit" : "company_sector", subjectId, clock.GetUtcNow()), token);

    private static Result<RegistryItem> NotFound() => Failure<RegistryItem>("registry.not_found", "O item não foi encontrado.");

    private static Result<RegistryItem> Duplicate() => Failure<RegistryItem>("registry.name.duplicate", "Já existe um item com esse nome.");

    private static Result<T> NameTooLong<T>() where T : notnull => Failure<T>("registry.name.invalid", "O nome deve ter até 100 caracteres.");

    private static Result<T> Failure<T>(string code, string message) where T : notnull =>
        Result<T>.Failure(new DomainError(code, message));
}
