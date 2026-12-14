namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>How far an order of the site went.</summary>
public enum SiteOrderStatus
{
    /// <summary>Waiting for the payment. With a boleto the portal may already exist: whether it is open is the entry's to say (<see cref="EntryStatus"/>).</summary>
    Pending = 0,

    /// <summary>Paid: the buyer may create the company's portal.</summary>
    Paid = 1,

    /// <summary>Paid, and the portal exists.</summary>
    Active = 2,

    /// <summary>The money went back, by a refund or a card dispute.</summary>
    Refunded = 3,
}
