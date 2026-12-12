namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>A payment as the gateway has it now: the order it names, how much it is and where it stands.</summary>
public sealed record GatewayPayment(string Id, Guid? OrderId, decimal Value, PaymentState State);
