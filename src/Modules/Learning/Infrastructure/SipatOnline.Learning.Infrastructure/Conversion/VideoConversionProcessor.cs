using Microsoft.Extensions.Logging;

namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>
/// Runs queued conversions: the upload becomes the library 720p and 480p, and the 1080p when its original is taller than
/// 720 lines (a video already online only gains the 480p; see <see cref="RenditionPlan"/>). Several instances may
/// share the queue: a job is claimed by one statement, kept with a renewed lease, and every later write is fenced
/// (<see cref="ConversionQueue"/>, <see cref="EfConversionJobs"/>). A broken file ends as "Failed" with the reason; it
/// never throws at the worker.
/// </summary>
public sealed class VideoConversionProcessor(
    ConversionQueue queue,
    ConversionFailure failure,
    VideoConversionRun run,
    ConversionLeases leases,
    VideoConversionActivity activity,
    ILogger<VideoConversionProcessor> logger)
{
    /// <summary>A job cut short this many times (the API keeps dying during it) stops instead of looping.</summary>
    public const int MaximumAttempts = ConversionQueue.MaximumAttempts;

    /// <inheritdoc cref="ConversionQueue.RequeueInterruptedAsync"/>
    public Task<int> RequeueInterruptedAsync(CancellationToken cancellationToken) => queue.RequeueInterruptedAsync(cancellationToken);

    /// <summary>
    /// Takes the oldest pending job for this instance in one statement: two workers never get the same row,
    /// and a row another worker is claiming right now is skipped instead of waited for. Null when nothing is pending.
    /// </summary>
    public Task<ClaimedConversionJob?> ClaimNextAsync(CancellationToken cancellationToken) =>
        queue.ClaimNextAsync(leases.Duration, cancellationToken);

    /// <summary>Claims and converts the oldest pending job. False when the queue is empty.</summary>
    public async Task<bool> ProcessNextAsync(CancellationToken cancellationToken)
    {
        var job = await ClaimNextAsync(cancellationToken);
        if (job is null)
        {
            return false;
        }

        await ProcessClaimedAsync(job, cancellationToken);
        return true;
    }

    /// <summary>Converts a job this instance claimed, renewing its lease meanwhile; stops and writes nothing once the lease is lost.</summary>
    public async Task ProcessClaimedAsync(ClaimedConversionJob job, CancellationToken cancellationToken)
    {
        using var running = activity.Begin();
        await using var lease = leases.Start(job.JobId);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, lease.Lost);
        try
        {
            var outcome = await run.ConvertAsync(job, lease, linked.Token);
            if (outcome.LeaseLost)
            {
                LogLeaseLost(job);
            }
            else if (outcome.Error is { } error)
            {
                logger.LogWarning("Conversion of video {VideoId} failed: {Error}", job.VideoId, error);
                await failure.FailAsync(job.JobId, job.VideoId, error, JobFence.Owned);
            }
            else if (outcome.Plan is { } plan)
            {
                LogConverted(job.VideoId, plan);
            }
        }
        catch (OperationCanceledException) when (lease.IsLost && !cancellationToken.IsCancellationRequested)
        {
            // Another worker owns the job now: its row, its source and its result are not ours to touch.
            LogLeaseLost(job);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Shutdown, not a failure: the job and the source stay for the next start.
            await ReturnAsync(job);
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Conversion of video {VideoId} failed", job.VideoId);
            await failure.FailAsync(job.JobId, job.VideoId, $"Falha ao converter o vídeo: {exception.Message}", JobFence.Owned);
        }
        finally
        {
            run.DeleteJobFolder(job.JobId);
        }
    }

    /// <inheritdoc cref="ConversionQueue.EnqueueMissingSd480Async"/>
    public Task<int> EnqueueMissingSd480Async(CancellationToken cancellationToken) => queue.EnqueueMissingSd480Async(cancellationToken);

    /// <inheritdoc cref="ConversionQueue.EnqueueOneMissingSd480Async"/>
    public Task<bool> EnqueueOneMissingSd480Async(ISet<Guid> tried, CancellationToken cancellationToken) =>
        queue.EnqueueOneMissingSd480Async(tried, cancellationToken);

    private async Task ReturnAsync(ClaimedConversionJob claimed)
    {
        try
        {
            // The cut-short run does not count towards the attempts limit.
            await queue.ReturnAsync(claimed);
        }
        catch (Exception exception)
        {
            // Left as Running: RequeueInterruptedAsync picks it up once its lease expires.
            logger.LogWarning(exception, "Could not return the conversion of video {VideoId} to the queue", claimed.VideoId);
        }
    }

    private void LogConverted(Guid videoId, RenditionPlan plan)
    {
        if (plan.AddsSd480Only)
        {
            logger.LogInformation("Video {VideoId} gained its 480p; its 720p was left untouched", videoId);
        }
        else
        {
            logger.LogInformation(
                plan.MakesFhd1080 ? "Video {VideoId} converted to 1080p, 720p and 480p" : "Video {VideoId} converted to 720p and 480p (its original is 720 lines or less)",
                videoId);
        }
    }

    private void LogLeaseLost(ClaimedConversionJob job) =>
        logger.LogWarning(
            "Conversion of video {VideoId} stopped: job {JobId} was taken over by another worker; nothing was recorded",
            job.VideoId,
            job.JobId);
}
