namespace SipatOnline.Tenancy.Application.Appearance;

/// <summary>
/// The new look of a company. The colors and the logo's address always change; the logo and the banner only when
/// <see cref="ReplaceLogo"/> or <see cref="ReplaceBanner"/> say so, and then null removes them.
/// </summary>
public sealed record CompanyAppearanceChange(
    Guid CompanyId,
    string? LogoReference,
    string PrimaryColor,
    string SecondaryColor,
    bool ReplaceLogo,
    byte[]? Logo,
    bool ReplaceBanner,
    byte[]? Banner,
    string? BannerContentType);
