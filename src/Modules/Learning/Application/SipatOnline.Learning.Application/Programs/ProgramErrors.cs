using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>The refusals of the days of a training, with the status each always had.</summary>
public static class ProgramErrors
{
    public static DomainError TenantRequired { get; } =
        new("tenant.context.required", "Não foi possível identificar a empresa.");

    public static DomainError NotFound { get; } =
        new("sipat.not_found", "O treinamento não foi encontrado.", ErrorKind.NotFound);

    public static DomainError WeekForbidden { get; } =
        new("sipat.week.forbidden", "Só a operação edita a semana no editor de vídeos.", ErrorKind.Forbidden);

    public static DomainError Finished { get; } =
        new("sipat.delivered", "Este treinamento já foi concluído. Use \"Encerrar\" e depois exclua; os certificados continuam com as pessoas.", ErrorKind.Conflict);

    public static DomainError Started { get; } =
        new("sipat.delivered", "Algum participante já começou este treinamento. Use \"Encerrar\" para tirá-lo dos participantes e depois exclua; os certificados continuam com as pessoas.", ErrorKind.Conflict);

    public static DomainError Cancelled { get; } =
        new("sipat.cancelled", "Este treinamento foi cancelado e não pode ser publicado.", ErrorKind.Conflict);

    public static DomainError EmptyToLaunch { get; } =
        new("sipat.plan_empty", "Monte os dias do treinamento antes de publicar.");

    public static DomainError EmptyToCopy { get; } =
        new("sipat.plan_empty", "O treinamento escolhido ainda não tem dias montados.");

    public static DomainError ReadyGone { get; } =
        new("sipat.ready_not_found", "Este treinamento pronto não está mais disponível para a sua empresa. Atualize a página e escolha outro.");

    public static DomainError GameNotFound { get; } =
        new("learning.game_module.not_found", "Um dos jogos não foi encontrado.");

    public static DomainError LimitBeforeLastDay { get; } =
        new("sipat.limit_before_last_day", "A data limite não pode ser antes do último dia do treinamento.");

    public static DomainError Undated(string day) =>
        new("sipat.day_undated",
            $"O dia \"{day}\" está sem data, e neste treinamento cada dia abre na sua data. Abra a grade do treinamento e escolha a data dele.");

    public static DomainError RepeatedVideo(string? video) =>
        new("learning.program.video_repeated_across_days",
            $"O vídeo \"{video}\" está em dois dias. Cada vídeo entra uma vez no treinamento.");

    public static DomainError SubjectNotAllowed(string day) =>
        new("sipat.subject_not_allowed", $"O dia \"{day}\" usa um assunto que não está disponível para a sua empresa.");
}
