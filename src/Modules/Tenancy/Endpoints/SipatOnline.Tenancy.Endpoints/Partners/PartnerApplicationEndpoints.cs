using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Tenancy.Application.Partners;
using SipatOnline.Tenancy.Endpoints.Orders;

namespace SipatOnline.Tenancy.Endpoints.Partners;

/// <summary>
/// The way in for a new partner: the site posts who asks to be one (no session and no CSRF token, since the site has
/// neither, with a per-address limit and a small body instead), the operation answers, and the approved partner opens
/// its demonstration company from its own address.
/// </summary>
public static class PartnerApplicationEndpoints
{
    /// <summary>The path the site posts to; its nginx and the platform's pass it to the API.</summary>
    public const string SitePath = "/api/site/partner-requests";

    public const string RateLimitPolicy = "site-partners";

    public static IEndpointRouteBuilder MapPartnerApplicationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(SitePath, async (ApplyAsPartnerCommand command, IUseCase<ApplyAsPartnerCommand, Guid> apply,
                CancellationToken cancellationToken) =>
            (await apply.HandleAsync(command, cancellationToken)).ToHttp(id => TypedResults.Ok(new IdAnswer(id))))
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithTags("Site")
            .WithName("ApplyAsPartner");

        endpoints.MapPost("/api/platform/partners/{partnerId:guid}/approval", async (Guid partnerId, PartnerApprovalRequest request,
                IUseCase<DecidePartnerApplicationCommand, Done> decide, CancellationToken cancellationToken) =>
            (await decide.HandleAsync(new DecidePartnerApplicationCommand(partnerId, request.Approve), cancellationToken))
                .ToHttp(_ => TypedResults.Ok(new PartnerApprovalAnswer(request.Approve))))
            .RequireAuthorization("ManagePlatform")
            .WithTags("Partners");

        endpoints.MapPost("/api/partner/demo", async (OpenPartnerDemoCommand command, IUseCase<OpenPartnerDemoCommand, Guid> open,
                CancellationToken cancellationToken) =>
            (await open.HandleAsync(command, cancellationToken)).ToHttp(id => TypedResults.Ok(new IdAnswer(id))))
            .RequireAuthorization("ManagePartner")
            .WithTags("Partners");

        // "Nova empresa" in the partner's panel: the site's checkout for a company of this partner, at its table
        endpoints.MapPost("/api/partner/purchases", async (
                IUseCase<IssuePartnerPurchaseCommand, string> issue, CancellationToken cancellationToken) =>
            (await issue.HandleAsync(new IssuePartnerPurchaseCommand(), cancellationToken)).ToHttp(url => TypedResults.Ok(new CheckoutAnswer(url))))
            .RequireAuthorization("ManagePartner")
            .WithTags("Partners");
        return endpoints;
    }
}
