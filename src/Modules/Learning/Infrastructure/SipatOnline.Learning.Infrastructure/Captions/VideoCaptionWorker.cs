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
