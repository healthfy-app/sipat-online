using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>How far the subtitles of the whole library are, and what the queue is doing.</summary>
public sealed class LibraryCaptionProgress(
    IVideoCaptionRows rows, ICaptionQueueStore queue, CaptionQueueSettings settings, VideoCaptionActivity activity, TimeProvider clock)
{
    public async Task<VideoCaptionProgress> ReadAsync(CancellationToken cancellationToken)
    {
        const string portuguese = CaptionLanguages.Portuguese;
        var counts = await rows.CountsAsync(cancellationToken);
        var captioned = counts.Made(portuguese);
        var empty = counts.Of(portuguese, CaptionStatus.Empty);
        var failed = counts.Of(portuguese, CaptionStatus.Failed);

        var run = activity.Current;
        // the engine said "not now": the queue waits for it, and the panel says so and until when
        var hold = activity.Held is { } held && held.ResumeAt > clock.GetUtcNow() ? held : null;
        return new VideoCaptionProgress(
            settings.Configured,
            settings.AutoCaption,
            await queue.IsPausedAsync(cancellationToken),
            counts.Videos,
            captioned,
            empty,
            failed,
            Waiting: Math.Max(0, counts.Videos - captioned - empty - failed),
            counts.Asked,
            run?.VideoId,
            run is null ? null : await rows.TitleAsync(run.VideoId, cancellationToken),
            run?.StartedAt,
            CurrentLanguage: run is not null && run.Doing != portuguese ? run.Doing : null,
            Translations(counts),
            hold?.ResumeAt,
            hold?.Daily ?? false);
    }

    /// <summary>Every language there is something in, and every one the queue translates to by itself.</summary>
    private List<CaptionTranslationProgress> Translations(CaptionCounts counts) =>
        counts.ByStatus.Select(item => item.Language).Where(language => language != CaptionLanguages.Portuguese)
            .Union(settings.Languages)
            .Order(StringComparer.Ordinal)
            .Select(language => new CaptionTranslationProgress(
                language, CaptionLabels.Of(language), counts.Made(language),
                counts.Of(language, CaptionStatus.Queued), counts.Of(language, CaptionStatus.Failed)))
            .ToList();
}
