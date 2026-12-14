namespace SipatOnline.Tenancy.Endpoints.Entries;

/// <summary>Where the operation says the money of an order is: Pending, Paid or Refunded.</summary>
public sealed record SayPaymentRequest(string? Payment);
