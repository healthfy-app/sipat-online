using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Urns;

/// <summary>An urn as a list: looked for by name, in the order of a column, a page at a time.</summary>
public static class UrnList
{
    private static readonly ColumnOrder<UrnColumn> ByName = new(UrnColumn.Name, false);

    public static Page<UrnPerson> Of(IEnumerable<UrnPerson> urn, ListAsked list)
    {
        var found = urn.Where(person => list.Words is not { } words || Portuguese.Finds(person.Person, words)).ToArray().ByText(person => person.Person, descending: false);
        return list.Page.Cut(InOrder(found, list.OrderOr(ByName)), person => person);
    }

    private static IReadOnlyList<UrnPerson> InOrder(IReadOnlyList<UrnPerson> found, ColumnOrder<UrnColumn> order) => order.Column switch
    {
        UrnColumn.Unit => found.ByText(person => person.Unit, order.Descending),
        UrnColumn.Sector => found.ByText(person => person.Sector, order.Descending),
        UrnColumn.DaysDone => found.ByNumber(person => person.DaysDone, order.Descending),
        UrnColumn.Chances => found.ByNumber(person => person.Chances, order.Descending),
        _ => found.ByText(person => person.Person, order.Descending),
    };
}
