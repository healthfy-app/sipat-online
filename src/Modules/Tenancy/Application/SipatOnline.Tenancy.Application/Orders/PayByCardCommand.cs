namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// What the card's page sends: the order's ticket, the token the gateway gave for the card and in how many months. The
/// address is the one the request came from, read by the server and never taken from the page.
/// </summary>
public sealed record PayByCardCommand(string? Ticket, string? Token, int Installments, string? Address)
{
    /// <summary>Without the ticket, the token and the address.</summary>
    public override string ToString() => $"{nameof(PayByCardCommand)} ({Installments}x)";
}
