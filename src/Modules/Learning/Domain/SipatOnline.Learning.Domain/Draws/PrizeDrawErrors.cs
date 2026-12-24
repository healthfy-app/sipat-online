using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Draws;

/// <summary>Why a prize draw is not made as asked, or does not go on.</summary>
public static class PrizeDrawErrors
{
    public static DomainError PrizesInvalid { get; } =
        new("draw.prizes_invalid", $"Escolha de 1 a {DrawPrizes.Maximum} prêmios por sorteio.");

    public static DomainError PrizeNameInvalid { get; } =
        new("draw.prize_name_invalid", $"Dê um nome a cada prêmio, com até {DrawNames.MaximumPrizeLength} letras, ou deixe todos sem nome.");

    public static DomainError PhotoInvalid { get; } =
        new("draw.photo_invalid", "Não foi possível usar a foto de um prêmio: escolha uma imagem PNG, JPEG ou WebP.");

    public static DomainError UnitsRequired { get; } =
        new("draw.units_required", "Escolha pelo menos uma unidade para o sorteio por unidade.");

    public static DomainError UnitsTooMany { get; } =
        new("draw.units_too_many", $"Escolha até {DrawTerms.MaximumUnits} unidades por sorteio.");

    public static DomainError EmptyPool { get; } =
        new("draw.empty_pool", "Ninguém cumpre a regra escolhida: a urna ficaria vazia.", ErrorKind.Conflict);

    /// <summary>The last one of the urn was not there: the absence is kept, as whoever was drawn does not go back to the urn, and the round can only be skipped.</summary>
    public static DomainError NobodyLeft { get; } =
        new("draw.nobody_left", "A ausência ficou gravada e não sobrou ninguém na urna para sortear. Pule esta rodada.", ErrorKind.Conflict);

    public static DomainError RoundInvalid { get; } =
        new("draw.round_invalid", "Esta rodada não é a da vez.", ErrorKind.Conflict);

    public static DomainError RoundNotEmpty { get; } =
        new("draw.round_not_empty", "Ainda há gente na urna desta rodada: sorteie em vez de pular.", ErrorKind.Conflict);

    public static DomainError Unfinished { get; } =
        new("draw.unfinished", "Termine todas as rodadas antes de publicar.", ErrorKind.Conflict);

    public static DomainError NameInvalid { get; } =
        new("draw.schedule_name_invalid", $"Dê um nome ao sorteio, com até {DrawNames.MaximumLength} letras.");
}
