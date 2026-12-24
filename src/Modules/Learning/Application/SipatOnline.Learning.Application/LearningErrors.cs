using System.Globalization;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application;

/// <summary>The refusals of the days and their videos, each with the status it always had.</summary>
public static class LearningErrors
{
    public static DomainError OperationOnly { get; } = new("learning.operation_only", "Acesso restrito à operação.", ErrorKind.Forbidden);

    public static DomainError CompanyNotFound { get; } = new("learning.company_not_found", "Empresa não encontrada.", ErrorKind.NotFound);

    public static DomainError ReportForbidden { get; } =
        new("learning.report_forbidden", "Você não tem permissão para acompanhar os treinamentos.", ErrorKind.Forbidden);

    public static DomainError NotParticipant { get; } =
        new("learning.participant_required", "Esta área é exclusiva para participantes.", ErrorKind.Forbidden);

    public static DomainError ParticipantUnknown { get; } =
        new("learning.actor_required", "Não foi possível identificar o participante.", ErrorKind.Forbidden);

    public static DomainError TenantRequired { get; } =
        new("learning.tenant_required", "Não foi possível identificar a empresa.");

    public static DomainError AssignedTrackNotFound { get; } =
        new("learning.track_not_found", "O conteúdo não foi encontrado ou não está atribuído a você.", ErrorKind.NotFound);

    public static DomainError LessonNotFound { get; } =
        new("learning.lesson_not_found", "Este vídeo não está mais no seu dia. Atualize a página para continuar.", ErrorKind.NotFound);

    public static DomainError ReportedPersonNotFound { get; } =
        new("learning.participant_not_found", "O colaborador não foi encontrado.", ErrorKind.NotFound);

    /// <summary>Something of a day that has not opened yet.</summary>
    public static DomainError DayClosed(DateOnly opensOn) =>
        new("learning.day_closed",
            $"Este dia abre em {opensOn.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}. Os dias que já abriram continuam disponíveis.", ErrorKind.Conflict);

    public static DomainError EvidenceInvalid { get; } =
        new("learning.evidence_invalid", "Não foi possível validar este trecho de reprodução.");

    public static DomainError RevisionMismatch { get; } =
        new("learning.progress.revision_mismatch", "Este dia mudou enquanto a página estava aberta. Atualize a página para continuar.");
}
