using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>The refusals of the certificate template. The route answers them as it always did: the message alone.</summary>
public static class CertificateTemplateErrors
{
    public static DomainError NotFound { get; } = new("tenant.certificate_template.not_found", "Não encontrado.", ErrorKind.NotFound);

    public static DomainError Both(string picture) =>
        new("tenant.certificate_template.both", $"{picture}: escolha entre enviar uma imagem ou remover a atual.");

    public static DomainError TooLarge(string picture, int maximumBytes) =>
        new("tenant.certificate_template.too_large", $"{picture} deve ter até {CertificatePictureLimits.Words(maximumBytes)}.", ErrorKind.TooLarge);

    public static DomainError NotAFile(string picture) =>
        new("tenant.certificate_template.invalid_file", $"{picture}: o arquivo não é válido.");

    public static DomainError Refused(string picture, string? refusal) =>
        new("tenant.certificate_template.refused", $"{picture} {refusal}");
}
