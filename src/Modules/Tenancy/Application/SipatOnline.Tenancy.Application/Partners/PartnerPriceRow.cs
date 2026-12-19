namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>
/// One bracket of people of the partner's price table: for each plan, smallest first, what the site charges a company
/// and what the partner pays for the same SIPAT. The difference is the partner's.
/// </summary>
public sealed record PartnerPriceRow(int People, IReadOnlyList<decimal> Site, IReadOnlyList<decimal> Resale);
