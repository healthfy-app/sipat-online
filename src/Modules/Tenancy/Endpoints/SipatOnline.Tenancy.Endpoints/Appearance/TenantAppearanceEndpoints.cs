using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Tenancy.Application.Appearance;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Domain.Appearance;

namespace SipatOnline.Tenancy.Endpoints.Appearance;

/// <summary>The company's administrator changes its colors, logo and entry banner in one go.</summary>
public static class TenantAppearanceEndpoints
{
    public static IEndpointRouteBuilder MapTenantAppearanceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/api/tenant/branding/appearance", async (
                TenantAppearanceRequest request,
                IUseCase<ChangeCompanyAppearanceCommand, TenantBrandingResponse> changeAppearance,
                CancellationToken cancellationToken) =>
            (await changeAppearance.HandleAsync(request.Command(), cancellationToken)).ToHttp(branding => TypedResults.Ok(branding)))
            .WithTags("Tenant")
            .RequireAuthorization("ManageCompany")
            .RequirePlan(PlanFeature.Branding)
            .WithMetadata(new RequestSizeLimitAttribute(TenantImageLimits.AppearanceRequestMaximumBytes));
        return endpoints;
    }
}
