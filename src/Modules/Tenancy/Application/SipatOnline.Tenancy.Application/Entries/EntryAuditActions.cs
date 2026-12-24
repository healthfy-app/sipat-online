using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>How the history writes what the operation decided about an order of the site.</summary>
public static class EntryAuditActions
{
    /// <summary>What the line is about: the order, in the company it opened when there is one.</summary>
    public const string Subject = "site_order";

    public const string Waiting = "order.entry.waiting";
    public const string Allowed = "order.entry.allowed";
    public const string Blocked = "order.entry.blocked";

    public const string PaymentPending = "order.payment.pending";
    public const string PaymentPaid = "order.payment.paid";
    public const string PaymentRefunded = "order.payment.refunded";

    /// <summary>The order was joined to the company its customer has.</summary>
    public const string Joined = "order.joined";

    public static string Of(EntryStatus entry) => entry switch
    {
        EntryStatus.Allowed => Allowed,
        EntryStatus.Blocked => Blocked,
        _ => Waiting,
    };

    public static string Of(OrderPaymentStatus payment) => payment switch
    {
        OrderPaymentStatus.Paid => PaymentPaid,
        OrderPaymentStatus.Refunded => PaymentRefunded,
        _ => PaymentPending,
    };
}
