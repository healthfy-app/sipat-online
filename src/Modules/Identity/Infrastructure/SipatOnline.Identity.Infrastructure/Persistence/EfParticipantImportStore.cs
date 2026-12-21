using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Identity.Application.Import;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Tenancy;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>
/// The company as the sheet reads it, from the platform's tables, and the save of what the sheet changed: the accounts
/// are filled in as <c>UserManager.CreateAsync</c> would fill them, all in the request's context and one save.
/// </summary>
public sealed class EfParticipantImportStore(
    PlatformDbContext db,
    UserManager<PlatformIdentityUser> users) : IParticipantImportStore
{
    /// <summary>The version of each person as the sheet read them: the save is refused if one changed since.</summary>
    private readonly Dictionary<Guid, string?> stamps = [];

    private readonly Dictionary<Guid, PlatformIdentityUser> kept = [];

    public Task<bool> UnitListedAsync(TenantId tenant, Guid unitId, CancellationToken cancellationToken) =>
        db.CompanyUnits.AnyAsync(unit => unit.Id == unitId && unit.TenantId == tenant.Value && unit.IsActive, cancellationToken);

    public async Task<ImportRoster> LoadAsync(TenantId tenant, CompanyReach reach, bool forSaving, CancellationToken cancellationToken)
    {
        var participantRole = await db.Roles.AsNoTracking()
            .Where(role => role.NormalizedName == PlatformRoles.Participant.ToUpperInvariant())
            .Select(role => (Guid?)role.Id).SingleOrDefaultAsync(cancellationToken);
        // only what the planner reads, untracked; the save takes back only whom the sheet changes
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
        if (forSaving)
        {
            foreach (var user in people) stamps[user.Id] = user.ConcurrencyStamp;
        }

        var levels = await CompanyLevels.OfAsync(db, tenant.Value, people.Select(user => user.Id).ToArray(), cancellationToken);
        var units = await db.CompanyUnits.AsNoTracking().OfCompany(tenant.Value)
            .Select(item => new CatalogEntry(item.Id, item.NameKey, item.IsActive)).ToListAsync(cancellationToken);
        var sectors = await db.CompanySectors.AsNoTracking().OfCompany(tenant.Value)
            .Select(item => new CatalogEntry(item.Id, item.NameKey, item.IsActive)).ToListAsync(cancellationToken);
        var rules = ProfileRules.None;
        var seats = await PeopleLimit.RoomAsync(db, tenant.Value, cancellationToken);
        return new ImportRoster(
            participantRole,
            people.Select(user => new ImportPerson(
                user.Id, user.EmployeeIdentifier, user.NormalizedEmployeeIdentifier, levels.GetValueOrDefault(user.Id), user.UnitId)
            {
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
            new RequiredProfileFields(rules.RequireRegistration, rules.RequireEmail, rules.RequirePhone, rules.RequireUnit, rules.RequireSector),
            seats is { } room ? new CompanySeats(room.Room, PeopleLimit.Message(room.Limit, 0, reach.WholeCompany)) : null);
    }

    public async Task<DomainError?> SeatsRefusalAsync(TenantId tenant, int adding, CompanyReach reach, CancellationToken cancellationToken)
    {
        var full = await PeopleLimit.CheckAsync(db, tenant.Value, adding, cancellationToken, reach.WholeCompany);
        if (full is not null) db.ChangeTracker.Clear();
        return full;
    }

    public async Task<bool> SaveAsync(ImportChanges changes, CancellationToken cancellationToken)
    {
        try
        {
            if (!await KeepChangedAsync(changes, cancellationToken))
            {
                db.ChangeTracker.Clear();
                return false;
            }

            foreach (var unit in changes.Units)
            {
                if (unit.Reactivate)
                    await db.CompanyUnits.Where(item => item.Id == unit.Id).ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, true), cancellationToken);
                else
                    db.CompanyUnits.Add(new CompanyUnitEntity
                    {
                        Id = unit.Id,
                        TenantId = changes.Tenant.Value,
                        Name = unit.Name,
                        NameKey = ProfileText.CatalogKey(unit.Name),
                        IsActive = true,
                        CreatedAt = changes.At,
                    });
            }

            foreach (var sector in changes.Sectors)
            {
                if (sector.Reactivate)
                    await db.CompanySectors.Where(item => item.Id == sector.Id).ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, true), cancellationToken);
                else
                    db.CompanySectors.Add(new CompanySectorEntity
                    {
                        Id = sector.Id,
                        TenantId = changes.Tenant.Value,
                        Name = sector.Name,
                        NameKey = ProfileText.CatalogKey(sector.Name),
                        IsActive = true,
                        CreatedAt = changes.At,
                    });
            }

            foreach (var person in changes.Changed) Change(person);
            foreach (var reset in changes.Passwords) Reset(reset);
            foreach (var account in changes.Accounts) Add(changes.Tenant, account);
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        // someone else saved the same people or logins at the same time; any other failure is a fault and goes up to the log
        catch (DbUpdateException exception) when (exception is DbUpdateConcurrencyException
            || exception.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task LinkPlacedAsync(TenantId tenant, CancellationToken cancellationToken)
    {
        db.ChangeTracker.Clear();
        await PlacedSectorLinks.LinkPlacedAsync(db, tenant.Value, cancellationToken);
    }

    /// <summary>
    /// Takes back, tracked, only the people the sheet changes, each checked against the version the sheet read: someone
    /// changed or gone since then makes the save fail as a save that collided would. False: one of them is no longer there.
    /// </summary>
    private async Task<bool> KeepChangedAsync(ImportChanges changes, CancellationToken cancellationToken)
    {
        var ids = changes.Changed.Select(person => person.Id).Concat(changes.Passwords.Select(reset => reset.PersonId)).Distinct().ToArray();
        if (ids.Length == 0) return true;
        var found = await db.Users.OfCompany(changes.Tenant.Value).Where(user => ids.Contains(user.Id)).ToListAsync(cancellationToken);
        foreach (var user in found)
        {
            if (stamps.TryGetValue(user.Id, out var stamp))
                db.Entry(user).Property(item => item.ConcurrencyStamp).OriginalValue = stamp;
            kept[user.Id] = user;
        }

        return ids.All(kept.ContainsKey);
    }

    /// <summary>What the sheet informed of someone who exists; what it left blank is what they already had.</summary>
    private void Change(ImportPerson person)
    {
        var user = kept[person.Id];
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
    private void Reset(PasswordReset reset)
    {
        var user = kept[reset.PersonId];
        user.PasswordHash = reset.PasswordHash;
        user.SecurityStamp = CompanyLevels.NewStamp();
        user.ConcurrencyStamp = Guid.NewGuid().ToString();
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;
    }

    /// <summary>What <c>UserManager.CreateAsync</c> would fill in: stamps, normalized names and the lockout of new accounts.</summary>
    private void Add(TenantId tenant, NewAccount account)
    {
        var person = account.Person;
        var userName = $"account-{person.Id:N}";
        db.Users.Add(new PlatformIdentityUser
        {
            Id = person.Id,
            UserName = userName,
            NormalizedUserName = users.NormalizeName(userName),
            TenantId = tenant.Value,
            EmployeeIdentifier = person.Login,
            NormalizedEmployeeIdentifier = person.NormalizedLogin,
            DisplayName = person.Name,
            CreatedAt = person.CreatedAt,
            IsActive = true,
            RegistrationNumber = person.RegistrationNumber,
            Email = person.Email,
            NormalizedEmail = users.NormalizeEmail(person.Email),
            Phone = person.Phone,
            UnitId = person.UnitId,
            SectorId = person.SectorId,
            PasswordHash = account.PasswordHash,
            SecurityStamp = CompanyLevels.NewStamp(),
            ConcurrencyStamp = Guid.NewGuid().ToString(),
            LockoutEnabled = users.SupportsUserLockout && users.Options.Lockout.AllowedForNewUsers,
        });
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = person.Id, RoleId = account.RoleId });
    }
}
