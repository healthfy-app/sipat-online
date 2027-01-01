using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Infrastructure.Persistence.Identity;

/// <summary>A page of people and of where they are, for every list that says only that.</summary>
public static class PeopleInPlace
{
    /// <summary>These people, the ones with the words looked for in the name or in the login, in the order asked for.</summary>
    public static Task<Page<PersonInPlace>> InPlaceAsync(this IQueryable<PlatformIdentityUser> people, PlatformDbContext db, ListAsked list, CancellationToken cancellationToken)
    {
        var rows = people.Select(person => person.Id).WithPeople(db, id => id).Named(list.Words);
        var (column, down) = list.OrderOr(PersonInPlace.ByName);
        var ordered = column switch
        {
            PersonInPlaceColumn.Unit => rows.ByOptional(row => row.Unit, down),
            PersonInPlaceColumn.Sector => rows.ByOptional(row => row.Sector, down),
            _ => rows.By(row => row.Name, down),
        };
        return ordered.ThenBy(row => row.Name).ThenBy(row => row.Fact)
            .PageAsync(list.Page, row => new PersonInPlace(row.Fact, row.Name!, row.Login!, row.Unit, row.Sector), cancellationToken);
    }
}
