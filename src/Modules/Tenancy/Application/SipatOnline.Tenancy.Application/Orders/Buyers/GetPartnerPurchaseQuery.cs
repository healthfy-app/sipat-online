namespace SipatOnline.Tenancy.Application.Orders.Buyers;

/// <summary>The site asks which partner a purchase ticket is of.</summary>
public sealed record GetPartnerPurchaseQuery(string? Ticket);
