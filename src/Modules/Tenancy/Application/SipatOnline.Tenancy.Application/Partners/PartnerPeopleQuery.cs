using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>
/// Which people: of one company or of all of them, whose name or login has these words, which page and how many in it
/// (up to 100), and the column of the order as the address names it.
/// </summary>
public sealed record PartnerPeopleQuery(Guid? CompanyId, string? Search, int Page, int PageSize, string? Sort = null, bool? Descending = null)
{
    public const int MaximumPageSize = 100;

    /// <summary>The list's own order, and the one a column that is not of the list falls back to.</summary>
    public static ColumnOrder<PartnerPeopleColumn> ByName { get; } = new(PartnerPeopleColumn.Name, false);

    public ColumnOrder<PartnerPeopleColumn> Order => ByName.Or(Sort, Descending) ?? ByName;
}
