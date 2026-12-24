using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Endpoints.Companies;

/// <summary>What the company can do on its plan, for its own administration.</summary>
public static class CompanyCapabilitiesEndpoints
{
    public static IEndpointRouteBuilder MapCompanyCapabilitiesEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/admin/capabilities", async (
                IUseCase<CompanyCapabilitiesQuery, CompanyCapabilitiesView> getCapabilities,
                CancellationToken cancellationToken) =>
            (await getCapabilities.HandleAsync(new CompanyCapabilitiesQuery(), cancellationToken))
                .ToHttp(capabilities => TypedResults.Ok(capabilities)))
            .WithTags("SIPAT plan")
            .RequireAuthorization("ManageUnits")
            .WithName("GetCompanyCapabilities");

        return endpoints;
    }
}
