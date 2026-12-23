using System.Globalization;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application;

/// <summary>The refusals of the days and their videos, each with the status it always had.</summary>
public static class LearningErrors
{
    public static DomainError NotAdministrator { get; } =
        new("learning.forbidden", "Você não tem permissão para administrar os treinamentos.", ErrorKind.Forbidden);

    public static DomainError ReportForbidden { get; } =
        new("learning.forbidden", "Você não tem permissão para acompanhar os treinamentos.", ErrorKind.Forbidden);

    public static DomainError NotParticipant { get; } =
        new("learning.forbidden", "Esta área é exclusiva para participantes.", ErrorKind.Forbidden);

    public static DomainError ParticipantUnknown { get; } =
        new("learning.actor_required", "Não foi possível identificar o participante.", ErrorKind.Forbidden);

    public static DomainError TenantRequired { get; } =
        new("learning.tenant_required", "Não foi possível identificar a empresa.");

    /// <summary>The administration's screens, asked outside any company.</summary>
    public static DomainError CompanyRequired { get; } =
        new("tenant.context.required", "Não foi possível identificar a empresa.");

    public static DomainError SipatNotFound { get; } =
        new("learning.sipat_not_found", "O treinamento não foi encontrado para esta empresa.", ErrorKind.NotFound);

    public static DomainError TrackNotFound { get; } =
        new("learning.track_not_found", "O conteúdo não foi encontrado.", ErrorKind.NotFound);

    public static DomainError AssignedTrackNotFound { get; } =
        new("learning.track_not_found", "O conteúdo não foi encontrado ou não está atribuído a você.", ErrorKind.NotFound);

    public static DomainError LessonNotFound { get; } =
        new("learning.lesson_not_found", "O vídeo não foi encontrado ou não está disponível para você.", ErrorKind.NotFound);

    public static DomainError DraftNotFound { get; } =
        new("learning.draft_not_found", "O conteúdo não possui uma revisão em rascunho.", ErrorKind.Conflict);

    public static DomainError PublishedRevisionNotFound { get; } =
        new("learning.published_revision_not_found", "O conteúdo ainda não possui uma revisão publicada.", ErrorKind.Conflict);

    public static DomainError DraftExists { get; } =
        new("learning.draft_exists", "O conteúdo já possui uma revisão em rascunho.", ErrorKind.Conflict);

    public static DomainError TrackNotPublished { get; } =
        new("learning.track_not_published", "Somente conteúdos publicados podem ser atribuídos.", ErrorKind.Conflict);

    public static DomainError ParticipantNotFound { get; } =
        new("learning.participant_not_found", "O participante não foi encontrado nesta empresa.", ErrorKind.NotFound);

    public static DomainError ReportedPersonNotFound { get; } =
        new("learning.participant_not_found", "O colaborador não foi encontrado.", ErrorKind.NotFound);

    public static DomainError AssignmentExists { get; } =
        new("learning.assignment_exists", "O conteúdo já está atribuído a este participante.", ErrorKind.Conflict);

    /// <summary>Something of a day that has not opened yet.</summary>
    public static DomainError DayClosed(DateOnly opensOn) =>
        new("learning.day_closed",
            $"Este dia abre em {opensOn.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}. Os dias que já abriram continuam disponíveis.", ErrorKind.Conflict);

    public static DomainError EvidenceInvalid { get; } =
        new("learning.evidence_invalid", "Não foi possível validar este trecho de reprodução.");

    public static DomainError RevisionMismatch { get; } =
        new("learning.progress.revision_mismatch", "O progresso pertence a outra revisão do conteúdo.");
}
