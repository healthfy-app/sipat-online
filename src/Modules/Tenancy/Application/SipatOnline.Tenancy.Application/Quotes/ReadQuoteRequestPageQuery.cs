using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>A page of the quotes made on the site, the newest first, for the operation.</summary>
/// <param name="Search">Looked for in the name, the e-mail, the company, the number of the quote and the CNPJ.</param>
public sealed record ReadQuoteRequestPageQuery(string? Search, PageRequest Page);
