namespace SipatOnline.Learning.Application.Captions;

/// <summary>What the operation asks of the subtitles of a video: make them, translate them, send its own, turn them off.</summary>
public sealed class CaptionCommands(
    ICaptionJobs jobs,
    ICaptionQueueStore queue,
    ICaptionFileFormat format,
    CaptionQueueSettings settings,
    TimeProvider clock)
{
    /// <summary>Puts one video at the front of the queue (again, if it already has subtitles: they stay until the new ones).</summary>
    public async Task<bool> RequestAsync(Guid videoId, CancellationToken cancellationToken)
    {
        if (!await jobs.IsReadyVideoAsync(videoId, cancellationToken))
        {
            return false;
        }

        var caption = await jobs.FindOrAddAsync(videoId, CaptionLanguages.Portuguese, cancellationToken);
        caption.Ask(clock.GetUtcNow());
        await jobs.SaveAsync(cancellationToken);
        return true;
    }

    /// <summary>
    /// Puts the translation of one video in the queue (again, when it has one: the old one stays until the new one, and
    /// a corrected one is given up). False when the video has no Portuguese subtitles to translate from.
    /// </summary>
    public async Task<bool> RequestTranslationAsync(Guid videoId, string language, CancellationToken cancellationToken)
    {
        if (!CaptionLanguages.IsTranslation(language) || !await jobs.HasReadyPortugueseAsync(videoId, cancellationToken))
        {
            return false;
        }

        await jobs.QueueTranslationAsync(videoId, language, keepRevised: false, clock.GetUtcNow(), cancellationToken);
        await jobs.SaveAsync(cancellationToken);
        return true;
    }

    /// <summary>Every video with Portuguese subtitles and no translation yet (or a failed one) goes to the queue. How many went.</summary>
    public async Task<int> RequestMissingTranslationsAsync(string language, CancellationToken cancellationToken)
    {
        if (!CaptionLanguages.IsTranslation(language)) return 0;
        var videos = await queue.WithoutTranslationAsync(language, cancellationToken);
        foreach (var videoId in videos)
        {
            await jobs.QueueTranslationAsync(videoId, language, keepRevised: true, clock.GetUtcNow(), cancellationToken);
        }

        await jobs.SaveAsync(cancellationToken);
        return videos.Count;
    }

    /// <summary>
    /// Subtitles written or corrected by a person, in any language: shown as they are and never replaced by the
    /// machine unless someone asks. False when the file has no cue to show or the video is not ours.
    /// </summary>
    public async Task<bool> UploadAsync(Guid videoId, string language, string vtt, CancellationToken cancellationToken)
    {
        // written again by us: the file is the player's, whatever the sender's editor did to its lines
        var normalized = format.Normalize(vtt);
        if (normalized is null || !await jobs.IsOwnVideoAsync(videoId, cancellationToken))
        {
            return false;
        }

        var caption = await jobs.FindOrAddAsync(videoId, language, cancellationToken);
        caption.ReplaceByHand(normalized, clock.GetUtcNow());
        if (caption.FeedsTranslations)
        {
            // the corrected Portuguese is what the other languages are made from
            foreach (var other in settings.Languages)
            {
                await jobs.QueueTranslationAsync(videoId, other, keepRevised: true, clock.GetUtcNow(), cancellationToken);
            }
        }

        await jobs.SaveAsync(cancellationToken);
        return true;
    }

    /// <summary>
    /// Turns the subtitles of a video off (the player stops showing them; the file stays) or back on.
    /// False when the video has no subtitles made.
    /// </summary>
    public async Task<bool> SetDisabledAsync(
        Guid videoId, bool disabled, CancellationToken cancellationToken, string language = CaptionLanguages.Portuguese)
    {
        var caption = await jobs.FindAsync(videoId, language, cancellationToken);
        if (caption?.Vtt is null)
        {
            return false;
        }

        caption.SetDisabled(disabled, clock.GetUtcNow());
        await jobs.SaveAsync(cancellationToken);
        return true;
    }
}
