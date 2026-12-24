namespace SipatOnline.Tenancy.Application.Orders.Charging;

/// <summary>The buyer of this order would rather pay another way. <paramref name="Address"/> is where the request came from, as the server saw it.</summary>
public sealed record ChangePaymentMethodCommand(string? Ticket, string? Method, string? Address = null);
