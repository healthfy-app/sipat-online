namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>The order a ticket opens. <see cref="Check"/> asks the gateway again, for a payment whose notice has not arrived.</summary>
public sealed record GetSiteOrderQuery(string? Ticket, bool Check);
