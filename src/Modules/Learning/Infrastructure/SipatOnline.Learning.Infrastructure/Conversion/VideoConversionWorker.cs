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

    /// <summary>The videos without a 480p already tried tonight (the date in Brasília): each one once a night.</summary>
    private readonly HashSet<Guid> triedTonight = [];
    private DateOnly triedOn;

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

                while (await ProcessNextAsync(stoppingToken) || await QueueOneMissingSd480Async(stoppingToken))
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

    /// <summary>
    /// With the queue empty, at night, the next video online without a 480p gains it: one at a time, so what is left at 5h
    /// waits for the next night.
    /// </summary>
    private async Task<bool> QueueOneMissingSd480Async(CancellationToken stoppingToken)
    {
        var today = Brasilia.Today(clock);
        if (triedOn != today)
        {
            triedOn = today;
            triedTonight.Clear();
        }

        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<VideoConversionProcessor>()
            .EnqueueOneMissingSd480Async(triedTonight, stoppingToken);
    }

    private async Task<bool> ProcessNextAsync(CancellationToken stoppingToken)
    {
        // A fresh scope (and DbContext) per job.
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<VideoConversionProcessor>().ProcessNextAsync(stoppingToken);
    }
}
