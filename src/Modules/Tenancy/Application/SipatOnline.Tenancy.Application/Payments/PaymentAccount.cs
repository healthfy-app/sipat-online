namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>
/// The account at the gateway that charges for the site: what it signs in with, the token its notices carry, whether it is
/// of the test environment, where no money moves, and the terms of the card when the site takes one typed on it.
/// </summary>
public sealed record PaymentAccount(string ClientId, string ClientSecret, string NoticeToken, bool IsTest, DateTimeOffset ConnectedAt,
    CardTerms? Card = null)
{
    /// <summary>Without the secrets: a record writes every field, and this one may end up in a log.</summary>
    public override string ToString() => $"{nameof(PaymentAccount)} (test: {IsTest}, connected: {ConnectedAt:O}, card: {Card is not null})";
}
