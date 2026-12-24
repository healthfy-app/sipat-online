using Microsoft.AspNetCore.Antiforgery;
using SipatOnline.Api.Endpoints.ClientError;
using SipatOnline.Api.Endpoints.WebVitals;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Endpoints.Orders;

namespace SipatOnline.Api.Middleware;

/// <summary>
/// Every write under /api needs the X-CSRF-TOKEN header. Checked here once, fail-closed, so a new endpoint
/// cannot forget it. Runs after authorization: an anonymous write still gets 401/403 first.
/// </summary>
internal sealed class ApiAntiforgeryMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IAntiforgery antiforgery)
    {
        if (RequiresToken(context.Request))
        {
            try
            {
                await antiforgery.ValidateRequestAsync(context);
            }
            catch (AntiforgeryValidationException)
            {
                await Refused(AccessErrors.AntiforgeryInvalid).ExecuteAsync(context);
                return;
            }
        }

        await next(context);
    }

    /// <summary>The words stay in the title: a page already open looks for them there to ask for another token and send again.</summary>
    private static IResult Refused(DomainError error) => TypedResults.Problem(
        statusCode: ErrorResults.StatusOf(error.Kind), title: error.Message, extensions: new Dictionary<string, object?> { ["code"] = error.Code });

    /// <summary>The browser's error reports: anonymous, log-only and rate-limited, sent even when there is no session.</summary>
    private static readonly PathString ClientErrorsPath = ClientErrorEndpoints.Path;

    /// <summary>What the content policy would block: the browser posts it by itself, with no header of ours.</summary>
    private static readonly PathString CspReportsPath = ClientErrorEndpoints.CspPath;

    /// <summary>The page's speed on the device: anonymous, metrics only, sent by sendBeacon (which carries no header).</summary>
    private static readonly PathString ClientVitalsPath = WebVitalsEndpoints.Path;

    /// <summary>The quotes and the orders of the public site, which has no session to protect: anonymous, small and rate-limited.</summary>
    private static readonly PathString SitePath = SiteOrderEndpoints.SitePath;

    private static bool RequiresToken(HttpRequest request) =>
        request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase) &&
        !request.Path.Equals(ClientErrorsPath, StringComparison.OrdinalIgnoreCase) &&
        !request.Path.Equals(CspReportsPath, StringComparison.OrdinalIgnoreCase) &&
        !request.Path.Equals(ClientVitalsPath, StringComparison.OrdinalIgnoreCase) &&
        !request.Path.StartsWithSegments(SitePath, StringComparison.OrdinalIgnoreCase) &&
        HttpWrites.IsWrite(request.Method);
}
