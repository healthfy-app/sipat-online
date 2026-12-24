namespace SipatOnline.Tenancy.Application.Orders.Buyers;

/// <summary>
/// The secret that takes the site's checkout to a new company of one partner: its manager asks for it in the partner's panel,
/// and it says which partner, for a short while. Signed by the server for this use only: nobody makes one from a partner's id,
/// and no other ticket opens as one. The company it buys is the partner's, at the partner's table.
/// </summary>
public interface IPartnerTickets
{
    string Issue(Guid partnerId);

    /// <summary>The partner of the ticket; null when it is not one of these, or its time is over.</summary>
    Guid? Read(string? ticket);
}
