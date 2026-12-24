using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Application.Certificates.Templates;

/// <summary>The refusals of the certificate template.</summary>
public static class CertificateTemplateErrors
{
    /// <summary>The template is of a company: outside one there is none to see.</summary>
    public static DomainError CompanyRequired { get; } = new(
        "tenant.certificate_template.company_required", "O certificado personalizado é de uma empresa. Entre em uma para ver o dela.", ErrorKind.Forbidden);

    public static DomainError NotFound { get; } = new("tenant.certificate_template.not_found", "Não encontrado.", ErrorKind.NotFound);

    /// <summary>The personalized certificate is not in the company's plan.</summary>
    public static PlanRefusal NotInPlan { get; } = new(PlanFeature.Certificate,
        $"O certificado personalizado está disponível a partir do plano {PlanFeatures.From(PlanFeature.Certificate)}.", "tenant.certificate.unavailable");

    public static DomainError Both(string picture) =>
        new("tenant.certificate_template.both", $"{picture}: escolha entre enviar uma imagem ou remover a atual.");

    public static DomainError TooLarge(string picture, int maximumBytes) =>
        new("tenant.certificate_template.too_large", $"{picture} deve ter até {CertificatePictureLimits.Words(maximumBytes)}.", ErrorKind.TooLarge);

    public static DomainError NotAFile(string picture) =>
        new("tenant.certificate_template.invalid_file", $"{picture}: o arquivo não é válido.");

    public static DomainError Refused(string picture, string? refusal) =>
        new("tenant.certificate_template.refused", $"{picture} {refusal}");
}
