using Microsoft.Extensions.Diagnostics.HealthChecks;
using SipatOnline.Infrastructure;

namespace SipatOnline.Api;

/// <summary>
/// Whether the API reaches its database, for <c>/health/ready</c>: a running process with the database out serves no one,
/// and <c>/health</c> alone answers healthy all the same. Asks for a connection and gives up soon, so a slow database
/// shows as unhealthy instead of holding the check.
/// </summary>
public sealed class DatabaseHealthCheck(PlatformDbContext db) : IHealthCheck
{
    private const int GiveUpAfterMilliseconds = 3_000;

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(GiveUpAfterMilliseconds);
        try
        {
            return await db.Database.CanConnectAsync(limit.Token)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("O banco não respondeu.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return HealthCheckResult.Unhealthy("O banco demorou demais para responder.");
        }
    }
}
