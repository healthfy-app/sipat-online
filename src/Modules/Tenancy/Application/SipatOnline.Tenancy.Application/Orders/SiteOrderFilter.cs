using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>Which orders of the site are asked for. With nothing asked, every one.</summary>
/// <param name="Search">Looked for in the company, its address, the buyer, the e-mail, the number of the order, the CNPJ and the telephone.</param>
/// <param name="Year">
/// The year of the sale as the finance counts it: of the day its payment came in or, of a company let in before paying, of the
/// day its boleto falls due. One that is still no sale is of the year it was made.
/// </param>
public sealed record SiteOrderFilter(string? Search = null, SiteOrderStatus? Status = null, int? Year = null);
