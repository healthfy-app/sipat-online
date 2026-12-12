namespace SipatOnline.Tenancy.Infrastructure.Payments;

/// <summary>The key that seals the payment account, under <c>SipatOnline:PaymentVault</c>: a secret of the deploy, never in the database.</summary>
public sealed class PaymentVaultOptions
{
    public const string SectionName = "SipatOnline:PaymentVault";

    /// <summary>32 random bytes in base64. Empty or of another size, no account is kept and the site does not charge.</summary>
    public string Key { get; set; } = string.Empty;
}
