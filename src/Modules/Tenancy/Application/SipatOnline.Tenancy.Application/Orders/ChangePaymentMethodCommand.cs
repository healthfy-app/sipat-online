namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>The buyer of this order would rather pay another way.</summary>
public sealed record ChangePaymentMethodCommand(string? Ticket, string? Method);
