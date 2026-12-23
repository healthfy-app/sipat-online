using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Tenancy.Application.Appearance;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Domain.Appearance;
using SipatOnline.Tenancy.Endpoints.Branding;

namespace SipatOnline.Tenancy.Endpoints.Appearance;

/// <summary>The company's administrator changes its colors, logo and entry banner in one go.</summary>
public static class TenantAppearanceEndpoints
{
    public static IEndpointRouteBuilder MapTenantAppearanceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/api/tenant/branding/appearance", async (
                TenantAppearanceRequest request,
                ICompanyPlans plans,
                IUseCase<ChangeCompanyAppearanceCommand, TenantBrandingResponse> changeAppearance,
                CancellationToken cancellationToken) =>
            {
                if (await BrandingPlan.RefusalAsync(plans, cancellationToken) is { } refusal) return refusal;
                var result = await changeAppearance.HandleAsync(new ChangeCompanyAppearanceCommand(request.PrimaryColor, request.SecondaryColor,
                    request.LogoBase64, request.RemoveLogo, request.BannerBase64, request.RemoveBanner), cancellationToken);
                return result.ToHttp(branding => Results.Ok(branding));
            })
            .RequireAuthorization("ManageCompany")
            .WithMetadata(new RequestSizeLimitAttribute(TenantImageLimits.AppearanceRequestMaximumBytes));
        return endpoints;
    }
}
