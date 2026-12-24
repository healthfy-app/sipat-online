using SipatOnline.Learning.Application.Captions.Work;

namespace SipatOnline.Learning.Application.Captions.Translations;

/// <summary>The videos with Portuguese subtitles and no translation to a language yet (or a failed one).</summary>
public sealed class MissingTranslations(ICaptionQueueStore queue, ICaptionJobs jobs, TimeProvider clock)
{
    /// <summary>Puts them all in the queue. How many went; what a person corrected is left alone.</summary>
    public async Task<int> QueueAsync(string language, CancellationToken cancellationToken)
    {
        var videos = await queue.WithoutTranslationAsync(language, cancellationToken);
        if (videos.Count == 0) return 0;
        await jobs.QueueTranslationsAsync(videos, language, clock.GetUtcNow(), cancellationToken);
        await jobs.SaveAsync(cancellationToken);
        return videos.Count;
    }
}
