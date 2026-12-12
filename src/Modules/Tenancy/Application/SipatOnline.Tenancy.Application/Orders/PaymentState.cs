namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>What the gateway says of a payment, in the three answers an order needs.</summary>
public enum PaymentState
{
    Waiting,
    Paid,
    Returned,
}
