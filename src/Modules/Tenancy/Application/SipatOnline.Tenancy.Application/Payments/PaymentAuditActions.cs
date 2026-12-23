namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>How the history writes what was done to the account the site charges by. The line is of no company.</summary>
public static class PaymentAuditActions
{
    public const string Subject = "payment_account";

    /// <summary>The only account there is: the site's.</summary>
    public const string SiteAccount = "site";

    public const string Connected = "payment.account.connected";

    /// <summary>The key was of Asaas' test environment: no money is real with it.</summary>
    public const string ConnectedTest = "payment.account.connected_test";

    public const string Disconnected = "payment.account.disconnected";
    public const string WaysChanged = "payment.account.ways";
}
