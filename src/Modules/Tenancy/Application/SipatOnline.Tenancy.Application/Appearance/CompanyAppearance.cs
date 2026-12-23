namespace SipatOnline.Tenancy.Application.Appearance;

/// <summary>The look of an active company as it is now, without its pictures: only the version of the banner, when there is one.</summary>
public sealed record CompanyAppearance(
    Guid Id,
    string Key,
    string Name,
    string? LogoReference,
    string? CustomDomain,
    bool Avatar3dDisabled,
    string? BannerVersion);
