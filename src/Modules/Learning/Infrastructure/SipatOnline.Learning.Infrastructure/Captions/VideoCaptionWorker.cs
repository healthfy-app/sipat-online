using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SipatOnline.Learning.Application.Captions.Work;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>
/// Turns the subtitles queue, one thing at a time, while the transcription is configured (see <see cref="CaptionTurn"/>). It
/// counts on being the only one: with a second API running, both would make, and pay for, the same subtitle. The day there
/// is one, each job is taken with a lease, as the conversion of the videos is (<see cref="Application.Conversion.ConversionLease"/>).
/// </summary>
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
                if (!caughtUp)
                {
                    // once, whatever comes of it: a trouble here never holds the subtitles
                    caughtUp = true;
                    await CatchUpAsync(stoppingToken);
                }

                await using var scope = scopes.CreateAsyncScope();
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

    /// <summary>In a scope of its own: a turn that found the subtitles in memory would not see what a person changes in them during it.</summary>
    private async Task CatchUpAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var signed = await scope.ServiceProvider.GetRequiredService<SignLanguageCatchUp>().QueueAsync(cancellationToken);
        if (signed > 0) logger.LogInformation("{Count} captioned videos went to the Libras queue", signed);
    }
}
