using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <param name="Skip">How many people were already shown.</param>
/// <param name="Sort">The column of the order, as the address names it.</param>
public sealed record CertificatePeopleQuery(CertificateFilter Filter, int Skip, string? Sort = null, bool? Descending = null)
{
    /// <summary>The page's own order, and the one a column that is not of the page falls back to.</summary>
    public static ColumnOrder<CertificatePeopleColumn> ByName { get; } = new(CertificatePeopleColumn.Name, false);

    public ColumnOrder<CertificatePeopleColumn> Order => ByName.Or(Sort, Descending) ?? ByName;
}
