using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>The refusals of the participant's certificates.</summary>
public static class CertificateErrors
{
    public static DomainError NotAllowed { get; } = new("learning.forbidden", "Acesso não autorizado.", ErrorKind.Forbidden);

    public static DomainError NotFound { get; } =
        new("learning.certificate_not_found", "Certificado não encontrado.", ErrorKind.NotFound);

    public static DomainError TrainingNotFound { get; } =
        new("learning.sipat_not_found", "O treinamento não foi encontrado para este participante.", ErrorKind.NotFound);

    public static DomainError Pending { get; } =
        new("learning.certificate_pending", "Conclua todos os cursos atribuídos a este treinamento para emitir o certificado.", ErrorKind.Conflict);

    /// <summary>It could be issued when the page was read, and cannot any more.</summary>
    public static DomainError Changed { get; } =
        new("learning.certificate_pending",
            "A situação dos cursos ou da logo mudou. Atualize a página antes de emitir o certificado.", ErrorKind.Conflict);

    public static DomainError Busy { get; } =
        new("learning.certificate_busy", "Outra atualização está em andamento. Aguarde um momento e tente emitir novamente.", ErrorKind.Conflict);
}
