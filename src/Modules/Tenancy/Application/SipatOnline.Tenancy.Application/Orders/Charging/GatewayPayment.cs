using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Orders.Charging;

/// <summary>A payment as the gateway has it now: the order it names, how much it is, where it stands and the way it is paid.</summary>
public sealed record GatewayPayment(string Id, Guid? OrderId, decimal Value, PaymentState State, PaymentMethod Method = PaymentMethod.Card);
