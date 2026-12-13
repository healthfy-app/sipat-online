namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>The buyer of an order that was paid, or that waits for its boleto, chooses the password and, when the address was taken meanwhile, another address.</summary>
public sealed record ActivateSiteOrderCommand(string? Ticket, string? Password, string? Key);
