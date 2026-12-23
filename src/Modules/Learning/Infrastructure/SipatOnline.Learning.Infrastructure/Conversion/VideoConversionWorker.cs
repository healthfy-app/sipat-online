using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>
/// The conversion worker of this instance: one video at a time, at low priority, while there is something to do (see
/// <see cref="ConversionTurn"/>). Other instances may run their own.
/// </summary>
public sealed class VideoConversionWorker(
    IServiceScopeFactory scopes, VideoConversionSignal signal, ConversionSettings settings, ILogger<VideoConversionWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RequeueInterruptedAsync(stoppingToken);
                while (await TurnAsync(stoppingToken))
                {
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                // Usually the database is unreachable; try again at the next signal or look.
                logger.LogError(exception, "The video conversion worker could not read the queue");
            }

            try
            {
                await signal.WaitAsync(settings.LookEvery, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
        }
    }

    /// <summary>Every round, not only at start: the worker that left a job behind may have been another instance.</summary>
    private async Task RequeueInterruptedAsync(CancellationToken stoppingToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var count = await scope.ServiceProvider.GetRequiredService<ConversionQueue>().RequeueInterruptedAsync(stoppingToken);
        if (count > 0) logger.LogInformation("{Count} interrupted video conversions returned to the queue", count);
    }

    /// <summary>A fresh scope (and DbContext) per turn.</summary>
    private async Task<bool> TurnAsync(CancellationToken stoppingToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ConversionTurn>().RunAsync(stoppingToken);
    }
}
