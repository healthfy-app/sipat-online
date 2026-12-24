namespace SipatOnline.Tenancy.Application.Orders.Renewals;

/// <summary>The checkout of a renewal reads the company of its ticket.</summary>
public sealed record GetRenewalQuery(string? Ticket);
