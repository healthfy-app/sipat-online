using Microsoft.AspNetCore.Mvc;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Api.Endpoints.ClientError;

/// <summary>
/// The browser reports its unhandled errors and failed requests here. It only writes a log line
/// (which reaches the dashboard with the other logs), so it needs no session and no CSRF token;
/// a per-IP limit and a small body keep it from being abused.
/// </summary>
internal static class ClientErrorEndpoints
{
    public const string Path = "/api/client-errors";

    public const string RateLimitPolicy = "client-errors";
    /// <summary>Named in the page's content policy (deploy/nginx/security-headers.conf): the browser posts here by itself.</summary>
    public const string CspPath = "/api/client-errors/csp";

    private const int LargestReport = 16_384;

    public static IEndpointRouteBuilder MapClientErrorEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(Path, async (
                ClientErrorReport report,
                IUseCase<ClientErrorReport, Done> reportError,
                CancellationToken cancellationToken) =>
            (await reportError.HandleAsync(report, cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .AllowAnonymous()
            .WhenCompanyCloses(StillAnswers.Everyone)
            .RequireRateLimiting(RateLimitPolicy)
            .WithMetadata(new RequestSizeLimitAttribute(LargestReport))
            .WithTags("Observability");
        endpoints.MapPost(CspPath, async (
                CspReport report,
                IUseCase<CspReport, Done> reportViolation,
                CancellationToken cancellationToken) =>
            (await reportViolation.HandleAsync(report, cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .AllowAnonymous()
            .WhenCompanyCloses(StillAnswers.Everyone)
            .RequireRateLimiting(RateLimitPolicy)
            .WithMetadata(new RequestSizeLimitAttribute(LargestReport))
            .WithTags("Observability");
        return endpoints;
    }
}
