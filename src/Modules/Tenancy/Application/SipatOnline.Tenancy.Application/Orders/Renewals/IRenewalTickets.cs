namespace SipatOnline.Tenancy.Application.Orders.Renewals;

/// <summary>
/// The secret that takes the site's checkout to another SIPAT of one company: its administrator asks for it in the panel, and
/// it says which company, and who asked, for a short while. It is signed by the server, for this use only, so nobody makes one
/// from a company's id nor turns the ticket of an order into one.
/// </summary>
public interface IRenewalTickets
{
    string Issue(RenewalTicketData data);

    /// <summary>What the ticket carries; null when it is not one of these, or its time is over.</summary>
    RenewalTicketData? Read(string? ticket);
}
