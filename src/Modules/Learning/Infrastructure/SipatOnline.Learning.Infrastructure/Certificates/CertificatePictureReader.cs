using Microsoft.Extensions.Logging;
using PdfSharp.Drawing;
using SipatOnline.Infrastructure.Pictures;
using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Learning.Infrastructure.Certificates;

/// <summary>
/// Reads the picture with the PDF library, the one that will draw it, and says in words why one was refused: each reason has
/// its own sentence, because a 119 KB cover refused with "up to 1 MB" sent the person after the wrong problem.
/// </summary>
public sealed class CertificatePictureReader(ILogger<CertificatePictureReader> logger) : ICertificatePictures
{
    private const int MaximumPixels = 4000;

    public PictureCheck Check(byte[] data, int maximumBytes)
    {
        if (data.Length > maximumBytes) return Refused($"deve ter até {CertificatePictureLimits.Words(maximumBytes)}.");
        if (TypeOf(data) is not { } contentType) return Refused("deve ser uma imagem PNG ou JPEG.");
        try
        {
            using var stream = new MemoryStream(data);
            using var image = XImage.FromStream(stream);
            return image.PixelWidth is < 1 or > MaximumPixels || image.PixelHeight is < 1 or > MaximumPixels
                ? Refused($"deve ter no máximo {MaximumPixels} px de largura e de altura; a enviada tem {image.PixelWidth} × {image.PixelHeight} px.")
                : new PictureCheck(contentType, null);
        }
        catch (Exception failure) when (failure is ArgumentException or InvalidOperationException or NotSupportedException or IOException)
        {
            return Refused("não pôde ser lida. Salve a imagem de novo como PNG ou JPEG comum e envie outra vez.");
        }
    }

    public bool TakesLogo(Guid companyId, byte[] data, string? contentType)
    {
        if (contentType == "image/png" && PngLogoValidator.IsValid(data)) return true;
        logger.LogWarning("Invalid certificate logo rejected for company {CompanyId}", companyId);
        return false;
    }

    /// <summary>By the first bytes, whatever the name of the file says.</summary>
    private static string? TypeOf(byte[] data) =>
        data.Length < 16 ? null
        : data.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) ? "image/png"
        : data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF ? "image/jpeg"
        : null;

    private static PictureCheck Refused(string words) => new(null, words);
}
