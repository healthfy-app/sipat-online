using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Tenancy.Application.Appearance;
using SipatOnline.Tenancy.Application.Branding;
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
                return result.IsSuccess ? Results.Ok(result.Value) : AsBefore(result.Error);
            })
            .RequireAuthorization("ManageCompany")
            .WithMetadata(new RequestSizeLimitAttribute(TenantImageLimits.AppearanceRequestMaximumBytes));
        return endpoints;
    }

    /// <summary>The refusal as this route gave it so far: no code, an empty answer when forbidden or not found.</summary>
    private static IResult AsBefore(DomainError error) => error.Kind switch
    {
        ErrorKind.Forbidden => Results.Forbid(),
        ErrorKind.NotFound => Results.NotFound(),
        _ => Results.Problem(statusCode: ErrorResults.StatusOf(error.Kind), detail: error.Message)
    };
}
