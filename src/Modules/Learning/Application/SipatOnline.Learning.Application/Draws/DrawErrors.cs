using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>The refusals of the end-of-training prize draw.</summary>
public static class DrawErrors
{
    public static DomainError Off { get; } =
        new("draw.off", "O sorteio não está habilitado para esta empresa. A SIPAT Online habilita na tela de funcionalidades.", ErrorKind.Forbidden);

    public static DomainError Forbidden { get; } =
        new("draw.forbidden", "Você não tem permissão para fazer o sorteio.", ErrorKind.Forbidden);

    public static DomainError NotFound { get; } =
        new("draw.not_found", "O sorteio não foi encontrado.", ErrorKind.NotFound);

    public static DomainError TrainingNotFound { get; } =
        new("draw.training_not_found", "O treinamento não foi encontrado nesta empresa.", ErrorKind.NotFound);

    public static DomainError UnitsOutOfReach { get; } =
        new("draw.units_out_of_reach", "Você só pode sortear entre as unidades que coordena.", ErrorKind.Forbidden);

    public static DomainError AlreadyDrawn { get; } =
        new("draw.exists", "Já existe um sorteio ao vivo em andamento neste treinamento para estas unidades. Termine ou cancele esse sorteio antes de começar outro.", ErrorKind.Conflict);

    public static DomainError Closed { get; } =
        new("draw.closed", "Este sorteio já foi publicado ou cancelado.", ErrorKind.Conflict);

    public static DomainError ScheduleTimeInvalid { get; } =
        new("draw.schedule_time_invalid", "Escolha a hora do sorteio.");

    public static DomainError ScheduleDayInvalid { get; } =
        new("draw.schedule_day_invalid", "Escolha um dia do treinamento. Um dia novo precisa ser salvo antes.");

    public static DomainError ScheduleDayUndated { get; } =
        new("draw.schedule_day_undated", "Este dia ainda não tem data: dê uma data a ele antes de programar o sorteio.");

    public static DomainError SchedulePast { get; } =
        new("draw.schedule_past", "Este dia e esta hora já passaram: escolha um momento que ainda vai chegar.");

    public static DomainError ScheduleFull { get; } =
        new("draw.schedule_full", $"Um treinamento tem no máximo {PrizeDraw.MaximumAhead} sorteios programados.", ErrorKind.Conflict);

    public static DomainError ScheduleDrawn { get; } =
        new("draw.schedule_drawn", "Este sorteio já foi feito: ele fica, com a sua ata.", ErrorKind.Conflict);

    /// <summary>A page opened before the absence said whose it is: nobody knows who was on its screen.</summary>
    public static DomainError AbsentUnknown { get; } =
        new("draw.absent_unknown", "Ninguém foi marcado como ausente: esta página está desatualizada. Atualize a página e tente de novo.");

    public static DomainError Busy { get; } =
        new("draw.busy", "Outra pessoa acabou de sortear esta rodada. Atualize a tela.", ErrorKind.Conflict);
}
