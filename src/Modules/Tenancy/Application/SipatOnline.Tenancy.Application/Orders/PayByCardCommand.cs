namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// What the card's page sends: the order's ticket and the token the gateway gave for the card. The address is the one the
/// request came from, read by the server and never taken from the page.
/// </summary>
public sealed record PayByCardCommand(string? Ticket, string? Token, string? Address)
{
    /// <summary>Without the ticket, the token and the address.</summary>
    public override string ToString() => nameof(PayByCardCommand);
}
