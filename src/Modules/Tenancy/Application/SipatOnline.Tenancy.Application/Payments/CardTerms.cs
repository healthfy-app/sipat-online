using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>
/// What the site needs to take a card typed on it: the CNPJ of the account at the gateway, the token the gateway gives for
/// the buyer's browser to hand it the card, and in how many months a purchase may be split. Neither is a secret: both
/// travel to every buyer's browser.
/// </summary>
public sealed record CardTerms(string Merchant, string Token, int Installments)
{
    /// <summary>The most the gateway splits a purchase in.</summary>
    public const int MostInstallments = 12;

    /// <summary>The terms as the operation typed them, or null when something is missing or out of form.</summary>
    public static CardTerms? Of(string? merchant, string? token, int installments) =>
        SiteOrderRules.Cnpj(merchant) is { } cnpj && PastedWord.Of(token) is { } word && installments is >= 1 and <= MostInstallments
            ? new CardTerms(cnpj, word, installments)
            : null;
}
