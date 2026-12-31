using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Quotes;

namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>A page of the quotes made on the site, the newest first unless a column is asked for, for the operation.</summary>
/// <param name="Search">Looked for in the name, the e-mail, the company, the number of the quote and the CNPJ.</param>
/// <param name="Sort">The column of the order, as the address names it.</param>
/// <param name="Recent">Only the ones of the last days, which the screen counts apart.</param>
public sealed record ReadQuoteRequestPageQuery(string? Search, PageRequest Page, string? Sort = null, bool? Descending = null, bool Recent = false)
{
    /// <summary>The list's own order.</summary>
    public static ColumnOrder<QuoteColumn> Newest { get; } = new(QuoteColumn.When, true);
}
