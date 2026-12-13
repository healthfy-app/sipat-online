namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>A payment as the gateway has it now: the order it names, how much it is, where it stands and whether it is a Pix.</summary>
public sealed record GatewayPayment(string Id, Guid? OrderId, decimal Value, PaymentState State, bool IsPix = false);
