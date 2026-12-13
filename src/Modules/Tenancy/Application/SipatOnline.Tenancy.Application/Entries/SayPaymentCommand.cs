namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>The operation says where the money of an order is. <paramref name="Payment"/> is one of OrderPaymentStatus, by name.</summary>
public sealed record SayPaymentCommand(Guid Id, string? Payment);
