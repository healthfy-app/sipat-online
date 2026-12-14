namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// Whether a company may come in before its payment is known. It is apart from the payment: the operation lets a company in
/// and the boleto goes on waiting, and each of the two changes when the operation wants. The number is kept in the database.
/// </summary>
public enum EntryStatus
{
    /// <summary>The order never asked for it: its company opens once it is paid.</summary>
    None = 0,

    /// <summary>A boleto was issued, and the operation has not said yet whether the company comes in before it is paid.</summary>
    Waiting = 1,

    Allowed = 2,

    /// <summary>The operation keeps the company out, paid or not.</summary>
    Blocked = 3,
}
