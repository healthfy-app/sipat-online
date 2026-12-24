namespace SipatOnline.Tenancy.Application.Orders.Charging;

/// <summary>Something happened to this charge, says the gateway or the buyer. What happened is read from the gateway.</summary>
public sealed record SettlePaymentCommand(string? ChargeId);
