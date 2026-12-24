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
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var whole = await PurgeAsync(stoppingToken);
                await Task.Delay(whole ? options.Every : options.RetryAfter, clock, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // the API is stopping
        }
    }

    /// <summary>
    /// One round. One that fails does not hold the others; false when any did (the database out of reach, or not migrated
    /// yet while the API starts), and then the next round comes sooner.
    /// </summary>
    private async Task<bool> PurgeAsync(CancellationToken cancellationToken)
    {
        var whole = true;
        await using var scope = scopes.CreateAsyncScope();
        foreach (var retention in scope.ServiceProvider.GetServices<IRetention>())
        {
            try
            {
                var count = await retention.PurgeAsync(clock.GetUtcNow(), cancellationToken);
                if (count > 0) logger.LogInformation("{Count} {Subject} past their time were deleted", count, retention.Subject);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                whole = false;
                logger.LogWarning(exception, "The {Subject} past their time could not be deleted", retention.Subject);
            }
        }

        return whole;
    }
}
