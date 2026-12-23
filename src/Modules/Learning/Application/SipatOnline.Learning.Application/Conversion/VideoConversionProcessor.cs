using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Conversion;

/// <summary>
/// Runs queued conversions: the upload becomes the library 720p and 480p, and the 1080p when its original is taller than
/// 720 lines (a video already online only gains the 480p; see <see cref="RenditionPlan"/>). Several instances may share
/// the queue: a job is claimed by one of them, kept with a renewed lease, and every later write is fenced
/// (<see cref="ConversionQueue"/>, <see cref="IConversionJobs"/>). A broken file ends as "Failed" with the reason; it
/// never throws at the worker.
/// </summary>
public sealed class VideoConversionProcessor(
    ConversionQueue queue,
    ConversionFailure failure,
    ConversionRun run,
    ConversionLeases leases,
    VideoConversionActivity activity,
    IConversionRunLog log)
{
    /// <summary>Claims and converts the oldest pending job. False when the queue is empty.</summary>
    public async Task<bool> ProcessNextAsync(CancellationToken cancellationToken)
    {
        if (await queue.ClaimNextAsync(cancellationToken) is not { } job) return false;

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
            await FinishAsync(job, await run.ConvertAsync(job, lease, linked.Token));
        }
        catch (OperationCanceledException) when (lease.IsLost && !cancellationToken.IsCancellationRequested)
        {
            // Another worker owns the job now: its row, its source and its result are not ours to touch.
            log.TakenOver(job);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Shutdown, not a failure: the job and the source stay for the next start.
            await ReturnAsync(job);
            throw;
        }
        catch (Exception exception)
        {
            log.Broke(job.VideoId, exception);
            await failure.FailAsync(job.JobId, job.VideoId, $"Falha ao converter o vídeo: {exception.Message}", JobFence.Owned);
        }
    }

    private async Task FinishAsync(ClaimedConversionJob job, ConversionOutcome outcome)
    {
        if (outcome.TakenOver)
        {
            log.TakenOver(job);
        }
        else if (outcome.Error is { } error)
        {
            log.NotConverted(job.VideoId, error);
            await failure.FailAsync(job.JobId, job.VideoId, error, JobFence.Owned);
        }
        else if (outcome.Plan is { } plan)
        {
            log.Converted(job.VideoId, plan);
        }
    }

    private async Task ReturnAsync(ClaimedConversionJob job)
    {
        try
        {
            // The cut-short run does not count towards the attempts limit.
            await queue.ReturnAsync(job);
        }
        catch (Exception exception)
        {
            // Left as Running: it is picked up once its lease expires (ConversionQueue.RequeueInterruptedAsync).
            log.NotReturned(job.VideoId, exception);
        }
    }
}
