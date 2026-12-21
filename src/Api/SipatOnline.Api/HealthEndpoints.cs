using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace SipatOnline.Api;

/// <summary>
/// <c>/health</c> says the process is up (the container's check: a database out must not restart the API);
/// <c>/health/ready</c> also asks the database, for the monitor and whoever needs to know the API really answers.
/// </summary>
public static class HealthEndpoints
{
    private const string Ready = "ready";

    public static IHealthChecksBuilder AddSipatHealthChecks(this IServiceCollection services) =>
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: [Ready]);

    public static void MapSipatHealthChecks(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false });
        endpoints.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains(Ready) });
    }
}
