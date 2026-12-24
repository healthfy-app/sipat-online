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
                .ToHttp(branding => TypedResults.Ok(branding)))
            .AllowAnonymous()
            .WhenCompanyCloses(StillAnswers.Everyone)
            .WithName("GetTenantBranding");

        return endpoints;
    }
}
