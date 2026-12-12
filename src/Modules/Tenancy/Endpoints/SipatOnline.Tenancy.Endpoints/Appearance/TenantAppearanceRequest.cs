namespace SipatOnline.Tenancy.Endpoints.Appearance;

public sealed record TenantAppearanceRequest(string PrimaryColor, string SecondaryColor, string? LogoBase64 = null, bool RemoveLogo = false,
    string? BannerBase64 = null, bool RemoveBanner = false);
