using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SipatOnline.Learning.Application.Draws;

namespace SipatOnline.Learning.Infrastructure.Draws;

/// <summary>Every 20 seconds, the draws set ahead whose hour came are drawn and published (see <see cref="ScheduledDrawRunner"/>).</summary>
public sealed class ScheduledDrawWorker(IServiceScopeFactory scopes, ILogger<ScheduledDrawWorker> logger) : BackgroundService
{
    /// <summary>The pause between two looks, in milliseconds: a draw comes out at most this late.</summary>
    public const int PauseMilliseconds = 20_000;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var drawn = await scope.ServiceProvider.GetRequiredService<ScheduledDrawRunner>().RunDueAsync(stoppingToken);
                if (drawn > 0) logger.LogInformation("{Count} scheduled prize draws were drawn at their hour", drawn);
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

            try { await Task.Delay(PauseMilliseconds, stoppingToken); }
            catch (OperationCanceledException) { return; }
        }
    }
}
