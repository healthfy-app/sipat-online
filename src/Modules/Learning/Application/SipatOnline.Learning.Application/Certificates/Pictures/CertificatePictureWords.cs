using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Application.Certificates.Pictures;

/// <summary>
/// Why a picture sent for a certificate was refused, after the name of its place: "A capa deve ser uma imagem PNG ou JPEG."
/// Each reason has its own sentence, because a 119 KB cover refused with "up to 1 MB" sent the person after the wrong problem.
/// </summary>
public static class CertificatePictureWords
{
    public const string WrongKind = "deve ser uma imagem PNG ou JPEG.";

    public const string Unreadable = "não pôde ser lida. Salve a imagem de novo como PNG ou JPEG comum e envie outra vez.";

    public static string TooHeavy(int maximumBytes) => $"deve ter até {CertificatePictureLimits.Words(maximumBytes)}.";

    public static string TooLarge(int maximumPixels, int width, int height) =>
        $"deve ter no máximo {maximumPixels} px de largura e de altura; a enviada tem {width} × {height} px.";
}
