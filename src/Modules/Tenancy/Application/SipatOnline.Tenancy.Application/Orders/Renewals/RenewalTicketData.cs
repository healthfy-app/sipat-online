namespace SipatOnline.Tenancy.Application.Orders.Renewals;

/// <summary>
/// What a renewal ticket carries, sealed: the company, and who asked for it in the panel, to start the checkout from when the
/// company never bought on the site. The name and e-mail never come from the site.
/// </summary>
public sealed record RenewalTicketData(Guid CompanyId, string? Name, string? Email);
