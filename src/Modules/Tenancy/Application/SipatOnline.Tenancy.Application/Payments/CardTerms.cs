using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>
/// What the site needs to take a card typed on it: the CNPJ of the account at the gateway, and the token the gateway gives
/// for the buyer's browser to hand it the card. Neither is a secret: both travel to every buyer's browser. There are no
/// months among them: a card pays the whole price at once.
/// </summary>
public sealed record CardTerms(string Merchant, string Token)
{
    /// <summary>The terms as the operation typed them, or null when something is missing or out of form.</summary>
    public static CardTerms? Of(string? merchant, string? token) =>
        SiteOrderRules.Cnpj(merchant) is { } cnpj && PastedWord.Of(token) is { } word ? new CardTerms(cnpj, word) : null;
}
