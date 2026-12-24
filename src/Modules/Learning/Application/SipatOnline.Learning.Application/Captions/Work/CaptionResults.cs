namespace SipatOnline.Learning.Application.Captions.Work;

/// <summary>
/// What a try of the queue reads before (when the subtitles last changed, the Portuguese to translate from) and keeps after
/// (the outcome).
/// </summary>
public sealed class CaptionResults(ICaptionJobs jobs, IVideoCaptionRows rows, CaptionQueueSettings settings, TimeProvider clock)
{
    /// <summary>
    /// When the subtitles last changed, asked before a try so that <see cref="RecordAsync"/> notices what changed during it
    /// (read on its own, not followed). With none yet, the date a new <see cref="VideoCaption"/> starts with.
    /// </summary>
    public async Task<DateTimeOffset> ChangedAtAsync(CaptionJob job, CancellationToken cancellationToken) =>
        (await rows.OfVideoAsync(job.VideoId, cancellationToken)).SingleOrDefault(row => row.Language == job.Language)?.UpdatedAt ?? default;

    /// <summary>The Portuguese subtitles a translation is made from; null when there are none or they are turned off.</summary>
    public async Task<string?> PortugueseSourceAsync(Guid videoId, CancellationToken cancellationToken) =>
        await jobs.FindAsync(videoId, CaptionLanguages.Portuguese, cancellationToken) is { Vtt: not null } caption
        && caption.Status != CaptionStatus.Disabled
            ? caption.Vtt
            : null;

    /// <summary>
    /// What a try gave (see <see cref="VideoCaption.Record"/>). New Portuguese subtitles send their translations to the queue
    /// again, by themselves (a corrected one stays).
    /// </summary>
    /// <param name="since">What <see cref="ChangedAtAsync"/> said before the try.</param>
    /// <returns>False, with nothing kept, when the video was deleted or its subtitles changed meanwhile.</returns>
    public async Task<bool> RecordAsync(CaptionJob job, DateTimeOffset since, CaptionOutcome outcome, CancellationToken cancellationToken)
    {
        var caption = await jobs.FindAsync(job.VideoId, job.Language, cancellationToken);
        if (caption is null)
        {
            if (!await jobs.VideoExistsAsync(job.VideoId, cancellationToken)) return false;
            jobs.Add(caption = new VideoCaption(job.VideoId, job.Language));
        }

        var kept = caption.Record(outcome, since, clock.GetUtcNow());
        if (kept && caption.FeedsTranslations)
        {
            foreach (var other in settings.Languages)
                await jobs.QueueTranslationAsync(job.VideoId, other, keepRevised: true, clock.GetUtcNow(), cancellationToken);
        }

        await jobs.SaveAsync(cancellationToken);
        return kept;
    }
}
