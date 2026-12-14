namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>Where the money of an order is, apart from its company being open or not.</summary>
public enum OrderPaymentStatus
{
    Pending,
    Paid,

    /// <summary>The money went back to the buyer.</summary>
    Refunded,
}
