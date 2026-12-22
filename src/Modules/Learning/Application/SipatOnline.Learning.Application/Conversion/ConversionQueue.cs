using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Conversion;

/// <summary>
/// The conversion queue several instances share: what is claimed, what comes back after a worker died or the API
/// stopped, and the videos online without a 480p that are queued to gain it.
/// </summary>
public sealed class ConversionQueue(
    IConversionJobs jobs, ConversionFailure failure, IVideoSourceStore sourceStore, IConversionLog log, TimeProvider clock)
{
    /// <summary>A job cut short this many times (the API keeps dying during it) stops instead of looping.</summary>
    public const int MaximumAttempts = 3;

    public const string TooManyInterruptions = "A conversão foi interrompida várias vezes. Envie o vídeo de novo.";

    /// <summary>
    /// Jobs left "Running" by a worker that stopped renewing them (its process died) go back to the queue.
    /// A job whose lease is still live is someone's current work and is left alone. Rows from before leases
    /// existed have none and count as abandoned. A job that used up its attempts is failed, never requeued.
    /// </summary>
    public async Task<int> RequeueInterruptedAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        foreach (var job in await jobs.AbandonedAsync(now, MaximumAttempts, cancellationToken))
        {
            await failure.FailAsync(job.JobId, job.VideoId, TooManyInterruptions, JobFence.Abandoned(now));
        }

        return await jobs.RequeueAbandonedAsync(now, MaximumAttempts, cancellationToken);
    }

    /// <summary>The oldest pending job, for this instance, for <paramref name="lease"/>. Null when nothing is pending.</summary>
    public Task<ClaimedConversionJob?> ClaimNextAsync(TimeSpan lease, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        return jobs.ClaimNextAsync(now, now + lease, cancellationToken);
    }

    /// <summary>A run cut short by a shutdown: the job and the source stay for the next start, the attempt does not count.</summary>
    public Task ReturnAsync(ClaimedConversionJob job) => jobs.ReturnAsync(job.JobId, CancellationToken.None);

    /// <summary>
    /// From 1h to 5h of Brasília nobody is watching: the worker queues then, on its own, the videos still without a 480p.
    /// </summary>
    public static bool IsNight(DateTimeOffset moment) => moment.ToOffset(Brasilia.Offset).Hour is >= 1 and < 5;

    /// <summary>
    /// Queues every ready video without a 480p; it gains only that, made from its current 720p, which is never
    /// re-encoded. It stays online meanwhile. One that failed before is tried again.
    /// </summary>
    public async Task<int> EnqueueMissingSd480Async(CancellationToken cancellationToken)
    {
        var count = 0;
        foreach (var videoId in await jobs.WithoutSd480Async(cancellationToken))
        {
            if (!await sourceStore.CopyFromRenditionAsync(videoId, Catalog.VideoRendition.Hd720, cancellationToken))
            {
                log.NotQueued(videoId);
                continue;
            }

            await jobs.EnqueueAsync(videoId, clock.GetUtcNow(), cancellationToken);
            count++;
        }

        return count;
    }
}
