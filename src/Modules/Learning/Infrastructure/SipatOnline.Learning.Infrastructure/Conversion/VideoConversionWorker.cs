using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>The conversion worker of this instance: one video at a time, at low priority. Other instances may run their own.</summary>
public sealed class VideoConversionWorker(
    IServiceScopeFactory scopes,
    VideoConversionSignal signal,
    TimeProvider clock,
    ILogger<VideoConversionWorker> logger) : BackgroundService
{
    public static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30);

    /// <summary>The last night (its date in Brasília) the videos without a 480p were queued.</summary>
    private DateOnly missingSd480QueuedOn;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Every round, not only at start: the worker that left a job behind may have been another instance.
                await using (var scope = scopes.CreateAsyncScope())
                {
                    var count = await scope.ServiceProvider.GetRequiredService<VideoConversionProcessor>()
                        .RequeueInterruptedAsync(stoppingToken);
                    if (count > 0)
                    {
                        logger.LogInformation("{Count} interrupted video conversions returned to the queue", count);
                    }
                }

                await QueueMissingSd480Async(stoppingToken);
                while (await ProcessNextAsync(stoppingToken))
                {
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                // Usually the database is unreachable; try again at the next signal or poll.
                logger.LogError(exception, "The video conversion worker could not read the queue");
            }

            try
            {
                await signal.WaitAsync(PollInterval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
        }
    }

    /// <summary>Once a night, while nobody is watching, the videos online without a 480p are queued to gain it.</summary>
    private async Task QueueMissingSd480Async(CancellationToken stoppingToken)
    {
        var now = clock.GetUtcNow();
        var tonight = Brasilia.DateOf(now);
        if (!ConversionQueue.IsNight(now) || missingSd480QueuedOn == tonight)
        {
            return;
        }

        await using var scope = scopes.CreateAsyncScope();
        var count = await scope.ServiceProvider.GetRequiredService<VideoConversionProcessor>().EnqueueMissingSd480Async(stoppingToken);
        missingSd480QueuedOn = tonight;
        if (count > 0)
        {
            logger.LogInformation("{Count} videos without a 480p were queued to gain it tonight", count);
        }
    }

    private async Task<bool> ProcessNextAsync(CancellationToken stoppingToken)
    {
        // A fresh scope (and DbContext) per job.
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<VideoConversionProcessor>().ProcessNextAsync(stoppingToken);
    }
}
