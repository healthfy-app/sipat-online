namespace SipatOnline.Learning.Application.Certificates;

public static class CertificatePictureLimits
{
    public const int MaximumCoverBytes = 1_000_000;
    public const int MaximumSmallPictureBytes = 256 * 1024;

    /// <summary>The limit in words, as the refusals say it.</summary>
    public static string Words(int maximumBytes) => maximumBytes >= 1_000_000 ? "1 MB" : "256 KB";
}
