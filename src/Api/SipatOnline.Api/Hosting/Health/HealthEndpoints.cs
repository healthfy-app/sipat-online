using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using SipatOnline.Learning.Application.Conversion;

namespace SipatOnline.Api.Hosting.Health;

/// <summary>
/// <c>/health</c> says the process is up (the container's check: a database out must not restart the API);
/// <c>/health/ready</c> also asks the database, for the monitor and whoever needs to know the API really answers;
/// <c>/health/conversion</c> says whether a video is being converted.
/// </summary>
internal static class HealthEndpoints
{
    private const string Root = "/health";

    private const string Ready = "ready";

    public static IServiceCollection AddSipatHealthChecks(this IServiceCollection services)
    {
        services.AddOptions<DatabaseHealthOptions>().BindConfiguration(DatabaseHealthOptions.SectionName)
            .Validate(options => options.GiveUpAfter > TimeSpan.Zero,
                $"{DatabaseHealthOptions.SectionName}:{nameof(DatabaseHealthOptions.GiveUpAfter)} must be greater than zero.")
            .ValidateOnStart();
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: [Ready]);
        return services;
    }

    /// <summary>Whether a request only asks how the API is: it is of no company and comes from inside the machine.</summary>
    public static bool IsHealth(PathString path) => path.StartsWithSegments(Root, StringComparison.OrdinalIgnoreCase);

    public static void MapSipatHealthChecks(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks(Root, new HealthCheckOptions { Predicate = _ => false });
        endpoints.MapHealthChecks($"{Root}/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains(Ready) });
        // Anonymous like /health: the Cloudflare Worker keeps the converter awake while this says busy.
        endpoints.MapGet($"{Root}/conversion", (VideoConversionActivity activity) => TypedResults.Ok(new { busy = activity.IsBusy }))
            .WithTags("Health")
            .WithDescription("Whether a video is being converted now.")
            .WithName("GetConversionHealth");
    }
}
