namespace SipatOnline.Tenancy.Application.Branding;

/// <summary>What the portal needs to paint a company: its look as saved, its plan, its 3D character and the version of its banner.</summary>
public sealed record CompanyBrandingView(
    Guid Id,
    string Key,
    string Name,
    string? LogoReference,
    string PrimaryColor,
    string SecondaryColor,
    string? CustomDomain,
    CompanyPlan Plan,
    bool Avatar3dDisabled,
    string? BannerVersion,
    bool IsPartner = false);
