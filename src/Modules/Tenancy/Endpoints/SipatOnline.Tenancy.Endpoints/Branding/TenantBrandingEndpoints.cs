using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Tenancy.Application.Branding;

namespace SipatOnline.Tenancy.Endpoints.Branding;

/// <summary>The look of the portal: read by every page, before anyone signs in, and changed by the company's administrator.</summary>
public static class TenantBrandingEndpoints
{
    public static IEndpointRouteBuilder MapTenantBrandingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tenant")
            .WithTags("Tenant");

        group.MapGet("/branding", async (
                HttpContext context,
                IPlatformHost platformHost,
                IUseCase<GetCompanyBrandingQuery, TenantBrandingResponse> getBranding,
                CancellationToken cancellationToken) =>
            (await getBranding.HandleAsync(new GetCompanyBrandingQuery(platformHost.Matches(context.Request.Host.Host)), cancellationToken))
                .ToHttp(branding => Results.Ok(branding)))
            .AllowAnonymous()
            .WithName("GetTenantBranding");

        group.MapPut("/branding", async (
                UpdateTenantBrandingRequest request,
                ICompanyPlans plans,
                IUseCase<UpdateTenantBrandingRequest, TenantBrandingResponse> updateBranding,
                CancellationToken cancellationToken) =>
            await BrandingPlan.RefusalAsync(plans, cancellationToken) is { } refusal
                ? refusal
                : (await updateBranding.HandleAsync(request, cancellationToken)).ToHttp(branding => Results.Ok(branding)))
            .RequireAuthorization("ManageCompany")
            .WithName("UpdateTenantBranding");

        return endpoints;
    }
}
