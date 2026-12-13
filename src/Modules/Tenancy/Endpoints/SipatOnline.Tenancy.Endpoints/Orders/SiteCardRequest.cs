namespace SipatOnline.Tenancy.Endpoints.Orders;

/// <summary>
/// What the card's page posts: the order's ticket, the token the gateway gave for the card and in how many months. Never
/// the card itself, and never an address: the server reads the one the request came from.
/// </summary>
public sealed record SiteCardRequest(string? Ticket, string? Token, int Installments)
{
    /// <summary>Without the ticket and the token.</summary>
    public override string ToString() => nameof(SiteCardRequest);
}
