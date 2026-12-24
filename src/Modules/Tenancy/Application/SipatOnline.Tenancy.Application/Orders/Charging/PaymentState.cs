namespace SipatOnline.Tenancy.Application.Orders.Charging;

/// <summary>What the gateway says of a payment, in the answers an order needs.</summary>
public enum PaymentState
{
    Waiting,

    /// <summary>A card was typed on the gateway's page and is being looked at for fraud: it may be charged at any moment.</summary>
    Checking,

    Paid,
    Returned,

    /// <summary>It can no longer be paid: expired, cancelled or refused. The order may be charged again.</summary>
    Ended,
}
