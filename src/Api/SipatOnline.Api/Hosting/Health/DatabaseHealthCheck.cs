using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Api.Hosting.Health;

/// <summary>
/// Whether the API reaches its database, for <c>/health/ready</c>: a running process with the database out serves no one,
/// and <c>/health</c> alone answers healthy all the same. Asks for a connection and gives up soon, so a slow database
/// shows as unhealthy instead of holding the check.
/// </summary>
internal sealed class DatabaseHealthCheck(PlatformDbContext db, IOptions<DatabaseHealthOptions> options) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(options.Value.GiveUpAfter);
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
