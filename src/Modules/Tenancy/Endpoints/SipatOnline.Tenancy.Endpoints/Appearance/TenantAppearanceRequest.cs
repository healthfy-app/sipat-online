using SipatOnline.Tenancy.Application.Appearance;

namespace SipatOnline.Tenancy.Endpoints.Appearance;

/// <summary>The two colors, and a logo or a banner in base64 to send, or the order to remove them.</summary>
public sealed record TenantAppearanceRequest(string PrimaryColor, string SecondaryColor, string? LogoBase64 = null, bool RemoveLogo = false,
    string? BannerBase64 = null, bool RemoveBanner = false)
{
    public ChangeCompanyAppearanceCommand Command() => new(PrimaryColor, SecondaryColor, LogoBase64, RemoveLogo, BannerBase64, RemoveBanner);
}
