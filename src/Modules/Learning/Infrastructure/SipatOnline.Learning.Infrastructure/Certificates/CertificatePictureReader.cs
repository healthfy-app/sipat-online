using Microsoft.Extensions.Logging;
using PdfSharp.Drawing;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Pictures;
using SipatOnline.Learning.Application.Certificates.Pictures;
using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Infrastructure.Certificates;

/// <summary>Reads the picture with the PDF library, the one that will draw it. Why one was refused is said by <see cref="CertificatePictureWords"/>.</summary>
public sealed class CertificatePictureReader(ILogger<CertificatePictureReader> logger) : ICertificatePictures
{
    private const int MaximumPixels = 4000;
    private const int SmallestPicture = 16;

    public PictureCheck Check(byte[] data, int maximumBytes)
    {
        if (data.Length > maximumBytes) return Refused(CertificatePictureWords.TooHeavy(maximumBytes));
        if (TypeOf(data) is not { } contentType) return Refused(CertificatePictureWords.WrongKind);
        try
        {
            using var stream = new MemoryStream(data);
            using var image = XImage.FromStream(stream);
            return image.PixelWidth is < 1 or > MaximumPixels || image.PixelHeight is < 1 or > MaximumPixels
                ? Refused(CertificatePictureWords.TooLarge(MaximumPixels, image.PixelWidth, image.PixelHeight))
                : new PictureCheck(contentType, null);
        }
        catch (Exception failure) when (failure is ArgumentException or InvalidOperationException or NotSupportedException or IOException)
        {
            return Refused(CertificatePictureWords.Unreadable);
        }
    }

    public bool TakesLogo(Guid companyId, byte[] data, string? contentType)
    {
        if (contentType == PictureType.Png &&
            PngLogoValidator.IsValid(data, CertificatePictureLimits.MaximumLogoBytes, CertificatePictureLimits.MaximumLogoPixels)) return true;
        logger.LogWarning("Invalid certificate logo rejected for company {CompanyId}", companyId);
        return false;
    }

    /// <summary>By the first bytes, whatever the name of the file says.</summary>
    private static string? TypeOf(byte[] data) =>
        data.Length >= SmallestPicture && PictureType.Of(data) is (PictureType.Png or PictureType.Jpeg) and var type ? type : null;

    private static PictureCheck Refused(string words) => new(null, words);
}
