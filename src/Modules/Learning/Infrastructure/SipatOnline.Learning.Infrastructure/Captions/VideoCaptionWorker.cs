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

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>Turns the subtitles queue, one thing at a time, while the transcription is configured (see <see cref="CaptionTurn"/>).</summary>
public sealed class VideoCaptionWorker(IServiceScopeFactory scopes, QueuePace pace, ILogger<VideoCaptionWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        var caughtUp = false;
        while (!stoppingToken.IsCancellationRequested)
        {
            var wait = pace.Idle;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                if (!caughtUp)
                {
                    // once, whatever comes of it: a trouble here never holds the subtitles
                    caughtUp = true;
                    var signed = await scope.ServiceProvider.GetRequiredService<SignLanguageCatchUp>().QueueAsync(stoppingToken);
                    if (signed > 0) logger.LogInformation("{Count} captioned videos went to the Libras queue", signed);
                }

                wait = await scope.ServiceProvider.GetRequiredService<CaptionTurn>().RunAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "The subtitles worker could not read the videos");
            }

            try
            {
                await Task.Delay(wait, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
