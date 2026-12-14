namespace SipatOnline.Tenancy.Endpoints.Orders;

/// <summary>What the order's page posts to pay another way. Never an address: the server reads the one the request came from.</summary>
public sealed record PaymentMethodRequest(string? Ticket, string? Method);
