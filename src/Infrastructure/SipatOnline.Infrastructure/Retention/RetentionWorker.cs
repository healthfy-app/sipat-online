using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Infrastructure.Retention;

/// <summary>Once a day, what each module kept longer than its time goes away for good.</summary>
public sealed class RetentionWorker(
    IServiceScopeFactory scopes,
    RetentionOptions options,
    TimeProvider clock,
    ILogger<RetentionWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PurgeAsync(stoppingToken);
                await Task.Delay(options.Every, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                // the database out of reach, or not migrated yet while the API starts: tried again later
                logger.LogWarning(exception, "The chat retention could not run");
                try { await Task.Delay(options.RetryAfter, stoppingToken); }
                catch (OperationCanceledException) { return; }
            }
        }
    }

    /// <summary>One round. The first that fails ends it: the next round starts them all again.</summary>
    private async Task PurgeAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        foreach (var retention in scope.ServiceProvider.GetServices<IRetention>())
        {
            var count = await retention.PurgeAsync(clock.GetUtcNow(), cancellationToken);
            if (count > 0) logger.LogInformation("{Count} {Subject} past their time were deleted", count, retention.Subject);
        }
    }
}
