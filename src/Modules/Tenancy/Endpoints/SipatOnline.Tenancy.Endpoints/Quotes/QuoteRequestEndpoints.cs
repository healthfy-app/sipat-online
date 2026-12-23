using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Tenancy.Application.Quotes;

namespace SipatOnline.Tenancy.Endpoints.Quotes;

/// <summary>
/// The quotes of the site (RAFA-0004). The site posts each one before it makes the PDF: no session and no CSRF token,
/// since the site has neither, with a per-address limit and a small body instead. The operation reads them.
/// </summary>
public static class QuoteRequestEndpoints
{
    /// <summary>The path the site posts to; its nginx and the platform's pass it to the API.</summary>
    public const string SitePath = "/api/site/quote-requests";

    public const string RateLimitPolicy = "site-quotes";

    public static IEndpointRouteBuilder MapQuoteRequestEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(SitePath, async (
                RegisterQuoteRequestCommand command,
                IUseCase<RegisterQuoteRequestCommand, RegisteredQuote> register,
                CancellationToken cancellationToken) =>
            (await register.HandleAsync(command, cancellationToken)).ToHttp(quote => Results.Ok(quote)))
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithTags("Site")
            .WithName("RegisterQuoteRequest");

        endpoints.MapGet("/api/platform/quote-requests", async (
                IUseCase<ListQuoteRequestsQuery, IReadOnlyList<QuoteRequest>> list,
                CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListQuoteRequestsQuery(), cancellationToken)).ToHttp(requests => Results.Ok(requests.Select(request => new
            {
                request.Id,
                request.RequestedAt,
                request.Name,
                request.Email,
                request.Company,
                request.Cnpj,
                Plan = request.Plan.ToString(),
                request.People,
                request.Value,
                request.Number,
                request.Delivery,
                request.Origin,
            }))))
            .RequireAuthorization("ManagePlatform")
            .WithTags("Platform operations")
            .WithName("ListQuoteRequests");

        return endpoints;
    }
}
