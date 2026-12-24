using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SipatOnline.Learning.Application.Draws.Scheduling;

namespace SipatOnline.Learning.Infrastructure.Draws;

/// <summary>
/// The draws set ahead are drawn and published at their hour (see <see cref="ScheduledDrawRunner"/>): the worker sleeps until
/// the next one, so it comes out at its second and not up to 20 seconds late, and looks again at least every 20 seconds
/// for the ones set or changed meanwhile.
/// </summary>
public sealed class ScheduledDrawWorker(IServiceScopeFactory scopes, TimeProvider clock, ILogger<ScheduledDrawWorker> logger) : BackgroundService
{
    /// <summary>The longest pause between two looks, in milliseconds: a draw set less than this before its hour comes out at most this late.</summary>
    public const int PauseMilliseconds = 20_000;

    /// <summary>The shortest pause, in milliseconds: a draw that could not be taken is not asked for again without a rest.</summary>
    public const int ShortestPauseMilliseconds = 100;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        while (!stoppingToken.IsCancellationRequested)
        {
            double pause = PauseMilliseconds;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var (drawn, next, failed) = await scope.ServiceProvider.GetRequiredService<ScheduledDrawRunner>().RunDueAsync(stoppingToken);
                if (drawn > 0) logger.LogInformation("{Count} scheduled prize draws were drawn at their hour", drawn);
                foreach (var failure in failed) logger.LogWarning(failure, "A scheduled prize draw could not run");
                if (next is { } at) pause = Math.Clamp((at - clock.GetUtcNow()).TotalMilliseconds, ShortestPauseMilliseconds, PauseMilliseconds);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                // the database out of reach, or not migrated yet while the API starts: tried again at the next turn
                logger.LogWarning(exception, "The scheduled prize draws could not run");
            }

            try { await Task.Delay(TimeSpan.FromMilliseconds(pause), stoppingToken); }
            catch (OperationCanceledException) { return; }
        }
    }
}
