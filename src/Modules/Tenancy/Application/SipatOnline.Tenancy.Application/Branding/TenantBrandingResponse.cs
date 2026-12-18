namespace SipatOnline.Tenancy.Application.Branding;

public sealed record TenantBrandingResponse(
    string TenantKey,
    string TenantName,
    string? LogoReference,
    string PrimaryColor,
    string SecondaryColor,
    string? CustomDomain,
    string? BannerReference = null,
    // the address is the operation's own, whatever look it is painted with (the operator inside a company gets the
    // company's): the sign-in and the session of that address are always the operation's
    bool PlatformPortal = false,
    // the company has the 3D character on, as every company starts: each person's avatar is alive where the device
    // draws it; the operation turns it off, and then it is its picture
    bool Avatar3d = false,
    // the address is a partner's: it signs in the partner's managers and opens the partner's panel
    bool PartnerPortal = false);
