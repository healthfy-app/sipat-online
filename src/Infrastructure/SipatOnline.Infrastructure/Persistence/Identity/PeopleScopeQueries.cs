using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;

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

    /// <summary>Only who has these words in the name or in the login; everyone when nothing was typed.</summary>
    public static IQueryable<PlatformIdentityUser> Named(this IQueryable<PlatformIdentityUser> people, string? words)
    {
        if (string.IsNullOrWhiteSpace(words)) return people;
        var pattern = SearchPattern.Containing(words);
        return people.Where(person =>
            EF.Functions.ILike(person.DisplayName, pattern, SearchPattern.Escape) || EF.Functions.ILike(person.EmployeeIdentifier, pattern, SearchPattern.Escape));
    }
}
