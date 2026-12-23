using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Activities;

/// <summary>The refusals of the games of a participant's day.</summary>
public static class ActivityErrors
{
    public static DomainError NotAllowed { get; } = new("learning.forbidden", "Acesso não autorizado.", ErrorKind.Forbidden);

    public static DomainError DayNotFound { get; } =
        new("learning.track_not_found", "Curso não encontrado para este participante.", ErrorKind.NotFound);

    public static DomainError OutcomeInvalid { get; } =
        new("learning.activity_invalid", "A atividade ou o resultado informado não é válido.");

    public static DomainError Unknown { get; } = new("learning.activity_invalid", "A atividade informada não é válida.");

    /// <summary>The game left the day while the page was open, or its place now is of another video.</summary>
    public static DomainError Stale { get; } =
        new("learning.activity.stale", "A lista de atividades mudou. Atualize a página.", ErrorKind.Conflict);
}
