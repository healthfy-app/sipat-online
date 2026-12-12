namespace SipatOnline.Tenancy.Application.Appearance;

/// <summary>The sizes the company's pictures may have, as the portal takes them and as it shows them.</summary>
public static class TenantImageLimits
{
    /// <summary>The logo is a PNG of up to 256 KB.</summary>
    public const int LogoMaximumBytes = 256 * 1024;

    /// <summary>The logo's width and height, each at most this many pixels.</summary>
    public const int LogoMaximumPixels = 2000;

    /// <summary>The longest base64 text a logo within the limit can take (4 characters for every 3 bytes): checked before decoding.</summary>
    public const int LogoBase64MaximumLength = (LogoMaximumBytes + 2) / 3 * 4;

    /// <summary>The entry banner is a PNG, JPEG or WebP of up to 1,5 MB.</summary>
    public const int BannerMaximumBytes = 1_500_000;

    /// <summary>A logo is shown small; this still prints well on the sign-up poster.</summary>
    public const int LogoWidth = 640;

    /// <summary>The widest the banner is sent to a light page.</summary>
    public const int BannerWidth = 1600;

    /// <summary>The largest look request: a logo and a banner in base64, with the colors.</summary>
    public const int AppearanceRequestMaximumBytes = 2_400_000;
}
