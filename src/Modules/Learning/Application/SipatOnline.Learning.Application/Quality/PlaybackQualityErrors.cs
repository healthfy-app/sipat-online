using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Quality;

/// <summary>The refusals of the operation's video quality pages.</summary>
public static class PlaybackQualityErrors
{
    public static DomainError Forbidden { get; } =
        new("learning.playback_quality.forbidden", "Somente a operação pode ver o Monitor de Desempenho.", ErrorKind.Forbidden);

    public static DomainError CompanyNotFound { get; } =
        new("learning.playback_quality.company_not_found", "A empresa não foi encontrada.", ErrorKind.NotFound);

    public static DomainError TrainingNotFound { get; } =
        new("learning.playback_quality.sipat_not_found", "O treinamento não foi encontrado nesta empresa.", ErrorKind.NotFound);

    public static DomainError PeriodInvalid { get; } =
        new("learning.playback_quality.period_invalid", "Escolha um período de até um ano.");
}
