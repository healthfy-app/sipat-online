namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>
/// The account at the gateway that charges for the site: what it signs in with, the token its notices carry and whether it is
/// of the test environment, where no money moves.
/// </summary>
public sealed record PaymentAccount(string ClientId, string ClientSecret, string NoticeToken, bool IsTest, DateTimeOffset ConnectedAt)
{
    /// <summary>Without the secrets: a record writes every field, and this one may end up in a log.</summary>
    public override string ToString() => $"{nameof(PaymentAccount)} (test: {IsTest}, connected: {ConnectedAt:O})";
}
