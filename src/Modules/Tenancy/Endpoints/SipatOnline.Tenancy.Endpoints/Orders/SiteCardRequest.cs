namespace SipatOnline.Tenancy.Endpoints.Orders;

/// <summary>
/// What the card's page posts: the order's ticket and the token the gateway gave for the card. Never the card itself, and
/// never an address: the server reads the one the request came from.
/// </summary>
public sealed record SiteCardRequest(string? Ticket, string? Token)
{
    /// <summary>Without the ticket and the token.</summary>
    public override string ToString() => nameof(SiteCardRequest);
}
