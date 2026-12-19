using SipatOnline.BuildingBlocks.Domain;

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

    public static DomainError PrizesInvalid { get; } =
        new("draw.prizes_invalid", "Escolha de 1 a 10 prêmios por sorteio.");

    public static DomainError PrizeNameInvalid { get; } =
        new("draw.prize_name_invalid", "Dê um nome a cada prêmio, com até 80 letras, ou deixe todos sem nome.");

    public static DomainError PhotoInvalid { get; } =
        new("draw.photo_invalid", "Não foi possível usar a foto de um prêmio: escolha uma imagem PNG, JPEG ou WebP.");

    public static DomainError UnitsRequired { get; } =
        new("draw.units_required", "Escolha pelo menos uma unidade para o sorteio por unidade.");

    public static DomainError UnitsOutOfReach { get; } =
        new("draw.units_out_of_reach", "Você só pode sortear entre as unidades que coordena.", ErrorKind.Forbidden);

    public static DomainError EmptyPool { get; } =
        new("draw.empty_pool", "Ninguém cumpre a regra escolhida: a urna ficaria vazia.", ErrorKind.Conflict);

    public static DomainError AlreadyDrawn { get; } =
        new("draw.exists", "Já existe um sorteio ao vivo em andamento neste treinamento para estas unidades. Termine ou cancele esse sorteio antes de começar outro.", ErrorKind.Conflict);

    public static DomainError Closed { get; } =
        new("draw.closed", "Este sorteio já foi publicado ou cancelado.", ErrorKind.Conflict);

    public static DomainError RoundInvalid { get; } =
        new("draw.round_invalid", "Esta rodada não é a da vez.", ErrorKind.Conflict);

    public static DomainError RoundNotEmpty { get; } =
        new("draw.round_not_empty", "Ainda há gente na urna desta rodada: sorteie em vez de pular.", ErrorKind.Conflict);

    public static DomainError Unfinished { get; } =
        new("draw.unfinished", "Termine todas as rodadas antes de publicar.", ErrorKind.Conflict);

    public static DomainError ScheduleNameInvalid { get; } =
        new("draw.schedule_name_invalid", "Dê um nome ao sorteio, com até 80 letras.");

    public static DomainError ScheduleTimeInvalid { get; } =
        new("draw.schedule_time_invalid", "Escolha a hora do sorteio.");

    public static DomainError ScheduleDayInvalid { get; } =
        new("draw.schedule_day_invalid", "Escolha um dia do treinamento. Um dia novo precisa ser salvo antes.");

    public static DomainError ScheduleDayUndated { get; } =
        new("draw.schedule_day_undated", "Este dia ainda não tem data: dê uma data a ele antes de programar o sorteio.");

    public static DomainError SchedulePast { get; } =
        new("draw.schedule_past", "Este dia e esta hora já passaram: escolha um momento que ainda vai chegar.");

    public static DomainError ScheduleFull { get; } =
        new("draw.schedule_full", "Um treinamento tem no máximo 20 sorteios.", ErrorKind.Conflict);

    public static DomainError ScheduleDrawn { get; } =
        new("draw.schedule_drawn", "Este sorteio já foi feito: ele fica, com a sua ata.", ErrorKind.Conflict);

    public static DomainError Busy { get; } =
        new("draw.busy", "Outra pessoa acabou de sortear esta rodada. Atualize a tela.", ErrorKind.Conflict);
}
