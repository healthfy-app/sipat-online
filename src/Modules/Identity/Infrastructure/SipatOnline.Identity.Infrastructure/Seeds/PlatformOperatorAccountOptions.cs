namespace SipatOnline.Identity.Infrastructure.Seeds;

/// <summary>One more owner of the platform. The password is only read when the account is made.</summary>
public sealed class PlatformOperatorAccountOptions
{
    public string? LoginIdentifier { get; set; }

    public string? DisplayName { get; set; }

    public string? Password { get; set; }
}
