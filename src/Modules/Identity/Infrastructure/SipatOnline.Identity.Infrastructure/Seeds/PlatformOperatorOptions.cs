namespace SipatOnline.Identity.Infrastructure.Seeds;

/// <summary>The owners of the platform, made on the first start: none without a password.</summary>
public sealed class PlatformOperatorOptions
{
    public const string SectionName = "SipatOnline:PlatformOperator";
    public const string DefaultLogin = "sipat.online.admin";
    public const string DefaultName = "Super Admin SIPAT Online";

    public string? LoginIdentifier { get; set; } = DefaultLogin;

    public string? DisplayName { get; set; } = DefaultName;

    public string? Password { get; set; }

    // more owners of the platform, created on the first start like the one above (each password is only read then)
    public List<PlatformOperatorAccountOptions> Additional { get; set; } = [];

    public bool NamesWhoseThePasswordIs =>
        string.IsNullOrEmpty(Password) || (!string.IsNullOrWhiteSpace(LoginIdentifier) && !string.IsNullOrWhiteSpace(DisplayName));
}
