using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <summary>The refusals of the administration's page of certificates.</summary>
public static class CompanyCertificateErrors
{
    /// <summary>The page shows no certificate, so there is no file to make.</summary>
    public static DomainError NothingToDownload { get; } =
        new("learning.certificates_none", "Nenhum certificado para baixar.", ErrorKind.NotFound);

    public static DomainError TooManyToDownload(int maximum) =>
        new("learning.certificates_too_many",
            $"São mais de {maximum} certificados. Escolha um treinamento ou uma unidade para baixar em partes.");
}
