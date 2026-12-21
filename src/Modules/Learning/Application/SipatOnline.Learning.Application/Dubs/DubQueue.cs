using SipatOnline.Learning.Application.Captions;

namespace SipatOnline.Learning.Application.Dubs;

/// <summary>What the dubs queue does next and what goes before the rest. Its pause is the subtitles queue's.</summary>
public sealed class DubQueue(IDubQueueStore store, IDubJobs jobs, CaptionQueueSettings settings, TimeProvider clock)
{
    /// <summary>The next dub asked for, or one whose try failed a while ago (with tries left).</summary>
    public Task<CaptionJob?> NextAsync(CancellationToken cancellationToken) =>
        store.NextAsync(clock.GetUtcNow() - settings.RetryAfter, settings.MaximumAttempts, cancellationToken);

    /// <summary>The dub the operation put at the front of the queue, the first one put there first; null when there is none.</summary>
    public Task<FrontJob?> FrontAsync(CancellationToken cancellationToken) => store.FrontAsync(cancellationToken);

    /// <summary>"Passar na frente": the dub of one video, already waiting in the queue, goes before everything else. False when it is not waiting.</summary>
    public async Task<bool> PutInFrontAsync(Guid videoId, string language, CancellationToken cancellationToken)
    {
        var dub = await jobs.FindAsync(videoId, language, cancellationToken);
        if (dub is null || dub.Status != DubStatus.Queued)
        {
            return false;
        }

        dub.PutInFront(clock.GetUtcNow());
        await jobs.SaveAsync(cancellationToken);
        return true;
    }
}
