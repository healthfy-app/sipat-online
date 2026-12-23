using Microsoft.EntityFrameworkCore;

namespace SipatOnline.Infrastructure.Persistence.Identity;

/// <summary>The names of people, and of the places they work in, by their ids: only the name is read from each row.</summary>
public static class PeopleNames
{
    public static Task<Dictionary<Guid, string>> NamesAsync(this IQueryable<PlatformIdentityUser> people, CancellationToken cancellationToken) =>
        people.AsNoTracking().Select(person => new { person.Id, person.DisplayName })
            .ToDictionaryAsync(person => person.Id, person => person.DisplayName, cancellationToken);

    public static Task<Dictionary<Guid, string>> NamesAsync(this IQueryable<CompanyUnitEntity> units, CancellationToken cancellationToken) =>
        units.AsNoTracking().Select(unit => new { unit.Id, unit.Name })
            .ToDictionaryAsync(unit => unit.Id, unit => unit.Name, cancellationToken);

    public static Task<Dictionary<Guid, string>> NamesAsync(this IQueryable<CompanySectorEntity> sectors, CancellationToken cancellationToken) =>
        sectors.AsNoTracking().Select(sector => new { sector.Id, sector.Name })
            .ToDictionaryAsync(sector => sector.Id, sector => sector.Name, cancellationToken);
}
