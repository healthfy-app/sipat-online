using SipatOnline.Learning.Application.Captions.Work;

namespace SipatOnline.Learning.Application.Dubs;

/// <summary>What waits in the dubs queue (it shares the worker, the items and the front of the subtitles queue).</summary>
public interface IDubQueueStore
{
    /// <summary>
    /// The dub waiting longest: asked for, or failed before <paramref name="retryBefore"/> with tries left.
    /// </summary>
    Task<CaptionJob?> NextAsync(DateTimeOffset retryBefore, int maximumAttempts, CancellationToken cancellationToken);

    /// <summary>The waiting dub put at the front first (and not asked for again since); null when there is none.</summary>
    Task<FrontJob?> FrontAsync(CancellationToken cancellationToken);
}
