namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// How many cards are tried in a stretch of time: by the whole site, and by whoever asks from one address. An order has its
/// own limit; these are for many orders, each trying a card that somebody wants to test. Such a flood puts the account at
/// the gateway at risk, and with it every sale. The limit of one address is the smaller, so that it alone cannot use up the
/// site's and leave every other buyer without the card.
/// </summary>
public interface ICardCeiling
{
    /// <summary>Takes one try out of the stretch for the address the request came from; false when the address, or the site, has none left.</summary>
    bool TryTake(string? address);
}
