using Microsoft.AspNetCore.Routing;

namespace SipatOnline.Tenancy.Endpoints;

/// <summary>The routes of the Tenancy module. The host maps them with one call.</summary>
public static class TenancyEndpoints
{
    public static IEndpointRouteBuilder MapTenancyEndpoints(this IEndpointRouteBuilder endpoints) => endpoints;
}
