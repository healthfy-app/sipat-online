namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>The buyer of a paid order chooses the password and, when the address was taken meanwhile, another address.</summary>
public sealed record ActivateSiteOrderCommand(string? Ticket, string? Password, string? Key);
