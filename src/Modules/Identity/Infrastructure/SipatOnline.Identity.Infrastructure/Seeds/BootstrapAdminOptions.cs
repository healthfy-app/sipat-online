namespace SipatOnline.Identity.Infrastructure.Seeds;

/// <summary>The administrator of the first company, made on the first start. All of it is given, or none.</summary>
public sealed class BootstrapAdminOptions
{
    public const string SectionName = "SipatOnline:BootstrapAdmin";

    public string? LoginIdentifier { get; set; }

    public string? DisplayName { get; set; }

    public string? Password { get; set; }

    public bool IsLeftOut => string.IsNullOrWhiteSpace(LoginIdentifier) && string.IsNullOrWhiteSpace(DisplayName) && string.IsNullOrEmpty(Password);

    public bool IsComplete => !string.IsNullOrWhiteSpace(LoginIdentifier) && !string.IsNullOrWhiteSpace(DisplayName) && !string.IsNullOrEmpty(Password);
}
