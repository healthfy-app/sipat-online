using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Infrastructure.Persistence.Identity;

public static class PeopleScopeQueries
{
    /// <summary>Only the people of the scope. It runs in the database: the others never leave it.</summary>
    public static IQueryable<PlatformIdentityUser> Within(this IQueryable<PlatformIdentityUser> people, PeopleScope scope)
    {
        if (scope.OnlyUnplaced) return people.Where(person => person.UnitId == null);
        if (scope.Units is null) return people;
        var units = scope.Units.ToArray();
        return people.Where(person => person.UnitId != null && units.Contains(person.UnitId.Value));
    }
}
