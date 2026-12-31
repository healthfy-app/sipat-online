using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Identity.Domain.Registry;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfRegistryQueries(PlatformDbContext db) : IRegistryQueries
{
    public async Task<CompanyRegistry> LoadAsync(TenantId company, CompanyReach reach, CancellationToken cancellationToken)
    {
        var tenant = company.Value;
        var reached = reach.Units?.ToArray();
        var people = Participants(tenant).Within(reach.Narrow(PeopleScope.Everyone));
        var links = await db.CompanyUnitSectors.AsNoTracking().OfCompany(tenant).Where(link => (reached == null || reached.Contains(link.UnitId))).ToListAsync(cancellationToken);
        var linked = links.Select(link => link.SectorId).Distinct().ToArray();
        var units = await db.CompanyUnits.AsNoTracking().OfCompany(tenant).Where(item => (reached == null || reached.Contains(item.Id)))
            .OrderBy(item => item.Name)
            .Select(item => new RegistryItem(item.Id, item.Name, item.IsActive, people.Count(user => user.UnitId == item.Id)))
            .ToListAsync(cancellationToken);
        var sectors = await db.CompanySectors.AsNoTracking().OfCompany(tenant).Where(item => (reached == null || linked.Contains(item.Id)))
            .OrderBy(item => item.Name)
            .Select(item => new RegistryItem(item.Id, item.Name, item.IsActive, people.Count(user => user.SectorId == item.Id)))
            .ToListAsync(cancellationToken);
        var pairs = await people.Where(user => user.UnitId != null && user.SectorId != null)
            .GroupBy(user => new { user.UnitId, user.SectorId })
            .Select(group => new { group.Key.UnitId, group.Key.SectorId, Count = group.Count() })
            .ToListAsync(cancellationToken);
        var unitSectors = links
            .Select(link => new UnitSector(link.UnitId, link.SectorId,
                pairs.FirstOrDefault(pair => pair.UnitId == link.UnitId && pair.SectorId == link.SectorId)?.Count ?? 0))
            .ToArray();
        var unplaced = reach.WholeCompany && units.Any(unit => unit.IsActive) ? await people.CountAsync(user => user.UnitId == null, cancellationToken) : 0;
        return new CompanyRegistry(units, sectors, unitSectors,
            // how many the company hired is the company's to know
            reach.WholeCompany ? await db.Tenants.AsNoTracking().Where(item => item.Id == tenant).Select(item => item.MaxPeople).SingleOrDefaultAsync(cancellationToken) : null,
            await people.CountAsync(cancellationToken), unplaced, reach.WholeCompany ? await CoordinatorsAsync(tenant, cancellationToken) : null);
    }

    public async Task<Page<RegistryPerson>> PeopleAsync(TenantId tenant, PeopleScope scope, Guid? sectorId, ListAsked list, CancellationToken cancellationToken)
    {
        var people = Participants(tenant.Value).Within(scope);
        if (sectorId is { } sector) people = people.Where(person => person.SectorId == sector);
        var rows = people.Select(person => person.Id).WithPeople(db, id => id).Named(list.Words);
        var (column, down) = list.OrderOr(RegistryPerson.ByName);
        var ordered = column switch
        {
            RegistryPersonColumn.Unit => rows.ByOptional(row => row.Unit, down),
            RegistryPersonColumn.Sector => rows.ByOptional(row => row.Sector, down),
            _ => rows.By(row => row.Name, down),
        };
        return await ordered.ThenBy(row => row.Name).ThenBy(row => row.Fact)
            .PageAsync(list.Page, row => new RegistryPerson(row.Fact, row.Name!, row.Login!, row.Unit, row.Sector), cancellationToken);
    }

    public Task<int> PeopleInAsync(TenantId tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken) =>
        kind == RegistryKind.Unit
            ? Participants(tenant.Value).CountAsync(user => user.UnitId == id, cancellationToken)
            : Participants(tenant.Value).CountAsync(user => user.SectorId == id, cancellationToken);

    /// <summary>The collaborators of the company with access: the same people its lists show. Who was taken out is not counted.</summary>
    private IQueryable<PlatformIdentityUser> Participants(Guid tenant) => db.People(tenant).AsNoTracking().Where(user => user.IsActive);

    private async Task<IReadOnlyList<UnitCoordinatorName>> CoordinatorsAsync(Guid tenant, CancellationToken cancellationToken) =>
        await (from item in db.UnitCoordinators.AsNoTracking().OfCompany(tenant)
               join user in db.Users.AsNoTracking() on item.UserId equals user.Id
               orderby user.DisplayName
               select new UnitCoordinatorName(item.UnitId, user.Id, user.DisplayName)).ToListAsync(cancellationToken);
}
