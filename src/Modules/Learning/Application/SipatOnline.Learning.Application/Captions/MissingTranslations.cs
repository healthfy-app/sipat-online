namespace SipatOnline.Learning.Application.Captions;

/// <summary>The videos with Portuguese subtitles and no translation to a language yet (or a failed one).</summary>
public sealed class MissingTranslations(ICaptionQueueStore queue, ICaptionJobs jobs, TimeProvider clock)
{
    /// <summary>Puts them all in the queue. How many went; what a person corrected is left alone.</summary>
    public async Task<int> QueueAsync(string language, CancellationToken cancellationToken)
    {
        if (!CaptionLanguages.IsTranslation(language)) return 0;
        var videos = await queue.WithoutTranslationAsync(language, cancellationToken);
        foreach (var videoId in videos)
            await jobs.QueueTranslationAsync(videoId, language, keepRevised: true, clock.GetUtcNow(), cancellationToken);
        await jobs.SaveAsync(cancellationToken);
        return videos.Count;
    }
}
