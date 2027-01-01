using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace SipatOnline.Infrastructure.Persistence.Identity;

/// <summary>Who the rows of a list are about, and the search over them. Only what a list shows of a person is read.</summary>
public static class PeopleOfRows
{
    /// <summary>
    /// Each row with whose it is. A row whose account is gone is still there, so the list has as many as were counted. On a
    /// page of many companies the units are read with the company filter off (<see cref="PlatformDbContext.AcrossCompanies"/>).
    /// </summary>
    public static IQueryable<OfPerson<TFact>> WithPeople<TFact>(this IQueryable<TFact> rows, PlatformDbContext db, Expression<Func<TFact, Guid>> whose) =>
        rows.LeftJoin(db.Users.AsNoTracking(), whose, person => person.Id, (row, person) => new { Row = row, Person = person })
            .LeftJoin(db.Tenants, of => of.Person!.TenantId, company => (Guid?)company.Id, (of, company) => new OfPerson<TFact>
            {
                Fact = of.Row,
                Name = of.Person!.DisplayName,
                Login = of.Person.EmployeeIdentifier,
                Unit = db.CompanyUnits.Where(unit => unit.Id == of.Person.UnitId).Select(unit => unit.Name).FirstOrDefault(),
                Sector = db.CompanySectors.Where(sector => sector.Id == of.Person.SectorId).Select(sector => sector.Name).FirstOrDefault(),
                Company = company!.Name,
            });

    /// <summary>Only the rows of whose name or login has these words; every row when nothing was typed.</summary>
    public static IQueryable<OfPerson<TFact>> Named<TFact>(this IQueryable<OfPerson<TFact>> rows, string? words)
    {
        if (words is null) return rows;
        var pattern = SearchPattern.Containing(words);
        return rows.Where(row => EF.Functions.ILike(row.Name!, pattern, SearchPattern.Escape) || EF.Functions.ILike(row.Login!, pattern, SearchPattern.Escape));
    }
}
