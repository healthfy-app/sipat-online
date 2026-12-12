namespace SipatOnline.Tenancy.Application.Appearance;

/// <summary>The two colors, and a logo or a banner in base64 to send, or the order to remove them.</summary>
public sealed record ChangeCompanyAppearanceCommand(
    string PrimaryColor,
    string SecondaryColor,
    string? LogoBase64,
    bool RemoveLogo,
    string? BannerBase64,
    bool RemoveBanner);
