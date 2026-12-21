namespace SipatOnline.Learning.Application.Captions;

/// <summary>What the subtitles queue does next, what goes before the rest, and its pause.</summary>
public sealed class CaptionQueue(
    ICaptionQueueStore store,
    ICaptionJobs jobs,
    CaptionQueueSettings settings,
    TimeProvider clock)
{
    /// <summary>
    /// The next thing to do: a translation waiting (or one whose try failed a while ago) first, then a video asked for
    /// by hand, then a video without Portuguese subtitles (newest first), or one whose try failed a while ago. A
    /// translation takes seconds and a transcription minutes: behind a long queue of Portuguese the Spanish never came.
    /// </summary>
    public async Task<CaptionJob?> NextAsync(CancellationToken cancellationToken)
    {
        if (await store.IsPausedAsync(cancellationToken))
        {
            return null;
        }

        var retryBefore = clock.GetUtcNow() - settings.RetryAfter;
        // a translation waits for the Portuguese of its video: it is made from it
        if (await store.NextTranslationAsync(retryBefore, settings.MaximumAttempts, cancellationToken) is { } translation)
        {
            return translation;
        }

        if (await store.NextAskedAsync(cancellationToken) is { } asked)
        {
            return new CaptionJob(asked, CaptionLanguages.Portuguese);
        }

        if (!settings.AutoCaption)
        {
            return null;
        }

        return await store.NextUncaptionedAsync(retryBefore, settings.MaximumAttempts, cancellationToken) is { } videoId
            ? new CaptionJob(videoId, CaptionLanguages.Portuguese)
            : null;
    }

    /// <summary>
    /// The item the operation put at the front of the queue, the first one put there first: Portuguese subtitles, or a
    /// translation whose Portuguese is ready. Null when there is none.
    /// </summary>
    public Task<FrontJob?> FrontAsync(CancellationToken cancellationToken) => store.FrontAsync(cancellationToken);

    /// <summary>
    /// "Passar na frente": the subtitles or the translation of one video, already waiting in the queue, go before
    /// everything else (dubs included). False when that item is not waiting.
    /// </summary>
    public async Task<bool> PutInFrontAsync(Guid videoId, string language, CancellationToken cancellationToken)
    {
        var caption = await jobs.FindAsync(videoId, language, cancellationToken);
        if (caption is null || caption.Status != CaptionStatus.Queued)
        {
            return false;
        }

        caption.PutInFront(clock.GetUtcNow());
        await jobs.SaveAsync(cancellationToken);
        return true;
    }

    public Task<bool> IsPausedAsync(CancellationToken cancellationToken) => store.IsPausedAsync(cancellationToken);

    /// <summary>Pauses or resumes the queue; the video being captioned at that moment still finishes.</summary>
    public Task SetPausedAsync(bool paused, CancellationToken cancellationToken) =>
        store.SetPausedAsync(paused, clock.GetUtcNow(), cancellationToken);
}
