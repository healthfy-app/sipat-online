namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// The secret that opens one order without a session: whoever made it gets it in the answer, and again by e-mail once it
/// is paid. It is signed by the server, so nobody makes one from an order's number.
/// </summary>
public interface ISiteOrderTickets
{
    string Issue(Guid orderId);

    Guid? Read(string? ticket);
}
