namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>What the gateway says of a payment, in the answers an order needs.</summary>
public enum PaymentState
{
    Waiting,
    Paid,
    Returned,

    /// <summary>It can no longer be paid: expired, cancelled or refused. The order may be charged again.</summary>
    Ended,
}
