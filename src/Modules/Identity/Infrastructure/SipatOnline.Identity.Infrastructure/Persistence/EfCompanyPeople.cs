using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Contracts;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>The people of the companies asked for, and of no other. The accounts have no company filter; the units do, and it is off for them here.</summary>
public sealed class EfCompanyPeople(PlatformDbContext db) : ICompanyPeople
{
    private static readonly string Participant = PlatformRoles.Participant.ToUpperInvariant();
    private static readonly string Administrator = PlatformRoles.ClientAdmin.ToUpperInvariant();
    private static readonly string Manager = PlatformRoles.PartnerManager.ToUpperInvariant();

    public async Task<IReadOnlyDictionary<Guid, PeopleCount>> CountAsync(IReadOnlyCollection<Guid> companies, CancellationToken cancellationToken)
    {
        if (companies.Count == 0) return new Dictionary<Guid, PeopleCount>();
        var roles = db.Roles.Where(role => role.NormalizedName == Participant || role.NormalizedName == Manager);
        var counted = await db.Users.AsNoTracking().InScope(CompanyScope.Of(companies)).Where(user => user.IsActive)
            .Join(db.UserRoles, user => user.Id, link => link.UserId, (user, link) => new { Company = user.TenantId, link.RoleId })
            .Join(roles, of => of.RoleId, role => role.Id, (of, role) => new { of.Company, IsManager = role.NormalizedName == Manager })
            .GroupBy(of => of.Company)
            .Select(group => new { Company = group.Key, Participants = group.Count(of => !of.IsManager), Managers = group.Count(of => of.IsManager) })
            .ToListAsync(cancellationToken);
        return counted.ToDictionary(row => row.Company!.Value, row => new PeopleCount(row.Participants, row.Managers));
    }

    public async Task<IReadOnlyList<AccountContact>> ManagersAsync(Guid partner, CancellationToken cancellationToken) =>
        await InRole(Manager, CompanyScope.Of(partner)).Where(user => user.IsActive)
            .OrderBy(user => user.DisplayName).ThenBy(user => user.Id)
            .Select(user => new AccountContact(user.DisplayName, user.EmployeeIdentifier, user.Email))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, AccountContact>> FirstAsync(IReadOnlyCollection<Guid> companies, CancellationToken cancellationToken)
    {
        if (companies.Count == 0) return new Dictionary<Guid, AccountContact>();
        var first = await db.Users.AsNoTracking().InScope(CompanyScope.Of(companies))
            .GroupBy(user => user.TenantId)
            .Select(group => group.OrderBy(user => user.CreatedAt)
                .Select(user => new { Company = user.TenantId, user.DisplayName, user.EmployeeIdentifier, user.Email }).First())
            .ToListAsync(cancellationToken);
        return first.ToDictionary(row => row.Company!.Value, row => new AccountContact(row.DisplayName, row.EmployeeIdentifier, row.Email));
    }

    public async Task<PeopleFound> FindAsync(PeopleSearch search, CancellationToken cancellationToken)
    {
        var people = InRole(Participant, CompanyScope.Of(search.Companies)).Named(search.Words);
        var total = await people.CountAsync(cancellationToken);
        var picked = search.By == PeopleColumn.Unit ? await ByUnitAsync(people, search, cancellationToken) : null;
        var stretch = picked is null
            ? (search.By == PeopleColumn.Status
                ? search.Descending ? people.OrderByDescending(user => user.IsActive) : people.OrderBy(user => user.IsActive)
                : search.Descending ? people.OrderByDescending(user => user.DisplayName) : people.OrderBy(user => user.DisplayName))
                .ThenBy(user => user.DisplayName).ThenBy(user => user.EmployeeIdentifier).ThenBy(user => user.Id)
                .Skip(search.Skip).Take(search.Take)
            : people.Where(user => picked.Contains(user.Id));
        var found = await stretch
            .Select(user => new
            {
                user.Id,
                user.DisplayName,
                user.EmployeeIdentifier,
                Company = user.TenantId!.Value,
                user.UnitId,
                user.IsActive,
                IsAdministrator = db.UserRoles.Any(link => link.UserId == user.Id && db.Roles.Any(role => role.Id == link.RoleId && role.NormalizedName == Administrator)),
            })
            .ToListAsync(cancellationToken);
        if (picked is not null) found = [.. found.OrderBy(person => Array.IndexOf(picked, person.Id))];
        var unitIds = found.Where(person => person.UnitId != null).Select(person => person.UnitId!.Value).Distinct().ToArray();
        var units = await UnitNamesAsync(unitIds, cancellationToken);

        return new PeopleFound(total, [.. found.Select(person => new CompanyPerson(person.Id, person.DisplayName, person.EmployeeIdentifier, person.Company,
            person.UnitId is { } unit ? units.GetValueOrDefault(unit) : null, person.IsAdministrator, person.IsActive))]);
    }

    private IQueryable<PlatformIdentityUser> InRole(string normalizedName, CompanyScope scope) =>
        db.Users.AsNoTracking().InScope(scope)
            .Where(user => db.UserRoles.Any(link => link.UserId == user.Id && db.Roles.Any(role => role.Id == link.RoleId && role.NormalizedName == normalizedName)));

    /// <summary>The names of these units, of whichever company: only the units of the people asked for get here.</summary>
    private Task<Dictionary<Guid, string>> UnitNamesAsync(Guid[] unitIds, CancellationToken cancellationToken) =>
        db.CompanyUnits.AcrossCompanies().Where(unit => unitIds.Contains(unit.Id)).NamesAsync(cancellationToken);

    /// <summary>
    /// The stretch wanted of these people by the name of their unit, who has none last. The units have a company filter that
    /// cannot be put off inside a query of the accounts, so the order is made here and only the stretch is read in full.
    /// </summary>
    private async Task<Guid[]> ByUnitAsync(IQueryable<PlatformIdentityUser> people, PeopleSearch search, CancellationToken cancellationToken)
    {
        var placed = await people.Select(user => new { user.Id, user.UnitId, user.DisplayName }).ToListAsync(cancellationToken);
        var unitIds = placed.Where(person => person.UnitId != null).Select(person => person.UnitId!.Value).Distinct().ToArray();
        var names = await UnitNamesAsync(unitIds, cancellationToken);
        var named = placed.Select(person => (person.Id, person.DisplayName, Unit: person.UnitId is { } unit ? names.GetValueOrDefault(unit) : null)).ToArray();
        var without = named.OrderBy(person => person.Unit is null);
        var byUnit = search.Descending
            ? without.ThenByDescending(person => person.Unit, StringComparer.OrdinalIgnoreCase)
            : without.ThenBy(person => person.Unit, StringComparer.OrdinalIgnoreCase);
        return [.. byUnit.ThenBy(person => person.DisplayName, StringComparer.OrdinalIgnoreCase).ThenBy(person => person.Id)
            .Skip(search.Skip).Take(search.Take).Select(person => person.Id)];
    }
}
