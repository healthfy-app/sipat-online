using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Appearance;

namespace SipatOnline.Tenancy.Application.Appearance;

/// <summary>Reads the pictures an administrator sends for the company's look, and refuses the ones the portal does not take.</summary>
internal static class AppearanceUpload
{
    /// <summary>The logo sent, as a PNG: nothing when none was sent, the refusal when it is not one the portal takes.</summary>
    public static DomainError? ReadLogo(string? base64, ILogoValidator logos, out byte[]? logo)
    {
        logo = null;
        if (base64 is null) return null;
        if (base64.Length > TenantImageLimits.LogoBase64MaximumLength) return AppearanceErrors.LogoTooLarge;
        if (Decode(base64) is not { } data) return AppearanceErrors.LogoUnreadable;
        if (data.Length > TenantImageLimits.LogoMaximumBytes) return AppearanceErrors.LogoTooLarge;
        if (!logos.IsValid(data)) return AppearanceErrors.LogoInvalid;
        logo = data;
        return null;
    }

    /// <summary>The banner sent and its kind of picture: nothing when none was sent, the refusal when it is not one the portal takes.</summary>
    public static DomainError? ReadBanner(string? base64, out byte[]? banner, out string? contentType)
    {
        banner = null;
        contentType = null;
        if (base64 is null) return null;
        if (Decode(base64) is not { } data) return AppearanceErrors.BannerUnreadable;
        if (data.Length > TenantImageLimits.BannerMaximumBytes) return AppearanceErrors.BannerTooLarge;
        if (PortalBannerValidator.DetectContentType(data) is not { } detected) return AppearanceErrors.BannerInvalid;
        banner = data;
        contentType = detected;
        return null;
    }

    private static byte[]? Decode(string base64)
    {
        try
        {
            return Convert.FromBase64String(base64);
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
