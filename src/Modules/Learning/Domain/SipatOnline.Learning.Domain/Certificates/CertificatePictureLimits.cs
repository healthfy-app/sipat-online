namespace SipatOnline.Learning.Domain.Certificates;

/// <summary>How large the pictures of a certificate may be.</summary>
public static class CertificatePictureLimits
{
    public const int MaximumCoverBytes = 1_000_000;

    public const int MaximumSmallPictureBytes = 256 * 1024;

    /// <summary>The logo the operation sets.</summary>
    public const int MaximumLogoBytes = 256 * 1024;

    public const int MaximumLogoPixels = 2000;
}
