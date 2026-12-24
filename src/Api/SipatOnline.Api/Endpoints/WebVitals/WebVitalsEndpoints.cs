using Microsoft.AspNetCore.Mvc;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Api.Endpoints.WebVitals;

/// <summary>
/// How fast the pages are on the people's own devices: the browser measures the Core Web Vitals (Google's web-vitals
/// library) and sends them here when the page is hidden or left. Like the error reports, it needs no session and no CSRF
/// token: a per-address limit and a tiny body keep it honest.
/// </summary>
internal static class WebVitalsEndpoints
{
    public const string Path = "/api/client-vitals";

    public const string RateLimitPolicy = "client-vitals";

    private const int LargestReport = 4_096;

    public static IEndpointRouteBuilder MapWebVitalsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(Path, async (
                VitalsReport report,
                HttpContext context,
                IUseCase<RecordWebVitalsCommand, Done> recordVitals,
                CancellationToken cancellationToken) =>
            (await recordVitals.HandleAsync(new RecordWebVitalsCommand(report, context.Request.Host.Host), cancellationToken))
                .ToHttp(_ => TypedResults.NoContent()))
            .AllowAnonymous()
            .WhenCompanyCloses(StillAnswers.Everyone)
            .RequireRateLimiting(RateLimitPolicy)
            .WithMetadata(new RequestSizeLimitAttribute(LargestReport))
            .WithTags("Observability");
        return endpoints;
    }
}
