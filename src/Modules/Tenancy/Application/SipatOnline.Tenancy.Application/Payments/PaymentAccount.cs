namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>
/// The account at Asaas that charges for the site: the key it is asked with, the token its notices carry, which the server
/// made, and the ways to pay that are on.
/// </summary>
public sealed record PaymentAccount(string ApiKey, string NoticeToken, DateTimeOffset ConnectedAt, PaymentWays Ways)
{
    private const string KeyStart = "$aact_";
    private const string TestKeyStart = "$aact_hmlg_";

    /// <summary>Whether it is of the test environment, where no money moves: the key itself says it.</summary>
    public bool IsTest => ApiKey.StartsWith(TestKeyStart, StringComparison.Ordinal);

    /// <summary>Whether a word has the form of a key, so that another thing pasted by mistake is told at once.</summary>
    public static bool IsKey(string word) => word.Length > TestKeyStart.Length && word.StartsWith(KeyStart, StringComparison.Ordinal);

    /// <summary>Without the secrets: a record writes every field, and this one may end up in a log.</summary>
    public override string ToString() => $"{nameof(PaymentAccount)} (test: {IsTest}, connected: {ConnectedAt:O}, {Ways})";
}
