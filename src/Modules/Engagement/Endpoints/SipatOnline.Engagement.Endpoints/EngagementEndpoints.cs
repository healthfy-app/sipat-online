using Microsoft.AspNetCore.Routing;

namespace SipatOnline.Engagement.Endpoints;

/// <summary>The routes of the Engagement module. The host maps them with one call; they move here as each area becomes use cases.</summary>
public static class EngagementEndpoints
{
    public static IEndpointRouteBuilder MapEngagementEndpoints(this IEndpointRouteBuilder endpoints) => endpoints;
}
