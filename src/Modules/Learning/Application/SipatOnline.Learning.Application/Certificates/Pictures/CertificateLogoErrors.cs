using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Application.Certificates.Pictures;

/// <summary>The refusals of the logo the operation sets for a company's certificates.</summary>
public static class CertificateLogoErrors
{
    private static readonly string Size = SizeWords.Of(CertificatePictureLimits.MaximumLogoBytes);

    /// <summary>The company has no logo of its own on the certificates.</summary>
    public static DomainError NotSent { get; } =
        new("learning.certificate_logo_not_found", "A logo do certificado não foi enviada.", ErrorKind.NotFound);

    public static DomainError PlanRequired { get; } =
        new("tenant.certificate.unavailable", "O certificado personalizado não está disponível no plano desta empresa.", ErrorKind.Forbidden);

    public static DomainError TooLarge { get; } =
        new("learning.certificate_logo_too_large", $"A logo deve ter até {Size}.", ErrorKind.TooLarge);

    public static DomainError Invalid { get; } =
        new("learning.certificate_logo_invalid",
            $"Envie uma imagem PNG válida, de até {Size} e {CertificatePictureLimits.MaximumLogoPixels} × {CertificatePictureLimits.MaximumLogoPixels} pixels.");
}
