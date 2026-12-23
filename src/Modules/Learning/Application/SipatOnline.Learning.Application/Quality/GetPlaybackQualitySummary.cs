using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Quality;

/// <summary>The one-page PDF of a company's video quality, with the sentence the operator reads aloud.</summary>
public sealed class GetPlaybackQualitySummary(CompanyQualityReading reading, IPlaybackQualityPdfRenderer pdf, TimeProvider clock)
    : IUseCase<PlaybackQualitySummaryQuery, PlaybackQualitySummary>
{
    public async Task<Result<PlaybackQualitySummary>> HandleAsync(PlaybackQualitySummaryQuery query, CancellationToken cancellationToken) =>
        (await reading.OfAsync(query.CompanyId, query.SipatId, query.Day, cancellationToken))
            .Map(quality => new PlaybackQualitySummary(pdf.Render(Content(quality)), $"qualidade-video-{quality.CompanyKey}.pdf"));

    private PlaybackQualityPdfContent Content(CompanyPlaybackQuality quality) => new(
        quality.CompanyName,
        quality.Sipats.FirstOrDefault(item => item.Id == quality.SipatId)?.Title ?? "Nenhum treinamento",
        quality.Day is { } day ? $"Dia {day}" : "Todos os dias",
        quality.Indicators,
        quality.ByHour,
        PlaybackQualityConclusion.For(quality.Indicators, quality.ByHour),
        clock.GetUtcNow());
}
