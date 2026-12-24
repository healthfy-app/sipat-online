namespace SipatOnline.Learning.Application.Captions.Work;

/// <summary>What a try of the queue reads before and keeps after: the Portuguese to translate from, and the outcome.</summary>
public sealed class CaptionResults(ICaptionJobs jobs, CaptionQueueSettings settings, TimeProvider clock)
{
    /// <summary>The Portuguese subtitles a translation is made from; null when there are none or they are turned off.</summary>
    public async Task<string?> PortugueseSourceAsync(Guid videoId, CancellationToken cancellationToken) =>
        await jobs.FindAsync(videoId, CaptionLanguages.Portuguese, cancellationToken) is { Vtt: not null } caption
        && caption.Status != CaptionStatus.Disabled
            ? caption.Vtt
            : null;

    /// <summary>What a try gave (see <see cref="VideoCaption.Record"/>); false, with nothing kept, when the video was deleted meanwhile.</summary>
    public async Task<bool> RecordAsync(
        Guid videoId, string status, string? vtt, string? error, CancellationToken cancellationToken,
        string language = CaptionLanguages.Portuguese, string? engine = null)
    {
        var caption = await jobs.FindAsync(videoId, language, cancellationToken);
        if (caption is null)
        {
            if (!await jobs.VideoExistsAsync(videoId, cancellationToken))
            {
                return false;
            }

            caption = new VideoCaption(videoId, language);
            jobs.Add(caption);
        }

        caption.Record(status, vtt, error, engine, clock.GetUtcNow());
        await jobs.SaveAsync(cancellationToken);
        return true;
    }

    /// <summary>New Portuguese subtitles: their translations are made again, by themselves (a corrected one stays).</summary>
    public async Task QueueTranslationsAsync(Guid videoId, CancellationToken cancellationToken)
    {
        foreach (var other in settings.Languages)
        {
            await jobs.QueueTranslationAsync(videoId, other, keepRevised: true, clock.GetUtcNow(), cancellationToken);
        }

        await jobs.SaveAsync(cancellationToken);
    }
}
