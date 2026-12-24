using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Import;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Tenancy.Contracts;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>
/// The company as the sheet reads it, from the platform's tables, and the save of what the sheet changed: the accounts
/// are filled in as <c>UserManager.CreateAsync</c> would fill them, all in the request's context and one save.
/// </summary>
public sealed class EfParticipantImportStore(
    PlatformDbContext db,
    UserManager<PlatformIdentityUser> users,
    ICompanySeats seats,
    TimeProvider clock) : IParticipantImportStore
{
    public Task<bool> UnitListedAsync(TenantId tenant, Guid unitId, CancellationToken cancellationToken) =>
        db.CompanyUnits.OfCompany(tenant.Value).AnyAsync(unit => unit.Id == unitId && unit.IsActive, cancellationToken);

    public async Task<ImportRoster> LoadAsync(TenantId tenant, CompanyReach reach, CancellationToken cancellationToken)
    {
        var participantRole = await db.Roles.AsNoTracking()
            .Where(role => role.NormalizedName == PlatformRoles.Participant.ToUpperInvariant())
            .Select(role => (Guid?)role.Id).SingleOrDefaultAsync(cancellationToken);

        // only what the planner reads; the save takes back only whom the sheet changes
        var people = await db.Users.AsNoTracking().OfCompany(tenant.Value)
            .Select(user => new
            {
                user.Id,
                user.EmployeeIdentifier,
                user.NormalizedEmployeeIdentifier,
                user.UnitId,
                user.DisplayName,
                user.DisplayNameLocked,
                user.PasswordHash,
                user.RegistrationNumber,
                user.Email,
                user.Phone,
                user.SectorId,
                user.ConcurrencyStamp,
            })
            .ToListAsync(cancellationToken);
        var levels = await CompanyLevels.OfAsync(db, tenant.Value, people.Select(user => user.Id).ToArray(), cancellationToken);

        var units = await db.CompanyList(tenant, RegistryKind.Unit)
            .Select(item => new CatalogEntry(item.Id, item.NameKey, item.IsActive)).ToListAsync(cancellationToken);
        var sectors = await db.CompanyList(tenant, RegistryKind.Sector)
            .Select(item => new CatalogEntry(item.Id, item.NameKey, item.IsActive)).ToListAsync(cancellationToken);
        var left = await seats.FreeAsync(tenant.Value, reach.WholeCompany, cancellationToken);

        return new ImportRoster(
            participantRole,
            people.Select(user => new ImportPerson(
                user.Id, user.EmployeeIdentifier, user.NormalizedEmployeeIdentifier, levels.GetValueOrDefault(user.Id), user.UnitId)
            {
                Version = user.ConcurrencyStamp,
                DisplayName = user.DisplayName,
                DisplayNameLocked = user.DisplayNameLocked,
                PasswordHash = user.PasswordHash,
                RegistrationNumber = user.RegistrationNumber,
                Email = user.Email,
                Phone = user.Phone,
                SectorId = user.SectorId,
            }).ToArray(),
            units,
            sectors,
            left is null ? null : new CompanySeats(left.Count, left.WhenNone));
    }

    public Task<DomainError?> SeatsRefusalAsync(TenantId tenant, int adding, CompanyReach reach, CancellationToken cancellationToken) =>
        seats.RefusalAsync(tenant.Value, adding, reach.WholeCompany, cancellationToken);

    public async Task<bool> SaveAsync(ImportChanges changes, CancellationToken cancellationToken)
    {
        if (!await ChangePeopleAsync(changes, cancellationToken)) return false;
        await ChangeListAsync(changes.Tenant, RegistryKind.Unit, changes.Units, cancellationToken);
        await ChangeListAsync(changes.Tenant, RegistryKind.Sector, changes.Sectors, cancellationToken);
        foreach (var account in changes.Accounts) NewAccountRow.Add(db, AccountRows.NewRow(account.Person, account.PasswordHash, users), account.RoleId);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        // someone else saved the same people or logins at the same time; any other failure is a fault and goes up to the log
        catch (DbUpdateException exception) when (exception is DbUpdateConcurrencyException || exception.IsUniqueViolation())
        {
            return false;
        }

        await PlacedSectorLinks.LinkPlacedAsync(db, changes.Tenant.Value, cancellationToken);
        return true;
    }

    /// <summary>
    /// Changes only the people the sheet does, each checked against the state the sheet read: someone changed or gone since
    /// then makes the save fail as a save that collided would. False: one of them is no longer there.
    /// </summary>
    private async Task<bool> ChangePeopleAsync(ImportChanges changes, CancellationToken cancellationToken)
    {
        var read = changes.Changed.Select(person => (person.Id, person.Version))
            .Concat(changes.Passwords.Select(reset => (Id: reset.PersonId, reset.Version))).DistinctBy(person => person.Id)
            .ToDictionary(person => person.Id, person => person.Version);
        if (read.Count == 0) return true;
        var ids = read.Keys.ToArray();
        var found = await db.Users.OfCompany(changes.Tenant.Value).Where(user => ids.Contains(user.Id)).ToDictionaryAsync(user => user.Id, cancellationToken);
        if (found.Count != ids.Length) return false;

        foreach (var user in found.Values) db.Entry(user).Property(item => item.ConcurrencyStamp).OriginalValue = read[user.Id];
        foreach (var person in changes.Changed) Change(found[person.Id], person);
        foreach (var reset in changes.Passwords) Reset(found[reset.PersonId], reset);
        return true;
    }

    /// <summary>Puts the units, or the sectors, the sheet adds in the company's list, and back in use the ones it had put away.</summary>
    private async Task ChangeListAsync(TenantId tenant, RegistryKind kind, IReadOnlyList<CatalogAddition> additions, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        foreach (var added in additions.Where(item => !item.Reactivate))
            db.AddToList(tenant, kind, new RegistryEntry(added.Id, added.Name, ProfileText.CatalogKey(added.Name), IsActive: true), now);
        var returning = additions.Where(item => item.Reactivate).Select(item => item.Id).ToArray();
        if (returning.Length == 0) return;
        foreach (var row in await db.CompanyList(tenant, kind).Where(row => returning.Contains(row.Id)).ToListAsync(cancellationToken)) row.IsActive = true;
    }

    /// <summary>What the sheet informed of someone who exists; what it left blank is what they already had.</summary>
    private void Change(PlatformIdentityUser user, ImportPerson person)
    {
        user.DisplayName = person.DisplayName;
        user.RegistrationNumber = person.RegistrationNumber;
        if (user.Email != person.Email)
        {
            user.Email = person.Email;
            user.NormalizedEmail = users.NormalizeEmail(person.Email);
        }

        user.Phone = person.Phone;
        user.UnitId = person.UnitId;
        user.SectorId = person.SectorId;
        user.ConcurrencyStamp = Guid.NewGuid().ToString();
    }

    /// <summary>The individual reset's way: the old sessions stop being valid and a lockout by the wrong password ends.</summary>
    private static void Reset(PlatformIdentityUser user, PasswordReset reset)
    {
        user.PasswordHash = reset.PasswordHash;
        user.SecurityStamp = CompanyLevels.NewStamp();
        user.ConcurrencyStamp = Guid.NewGuid().ToString();
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;
    }
}
