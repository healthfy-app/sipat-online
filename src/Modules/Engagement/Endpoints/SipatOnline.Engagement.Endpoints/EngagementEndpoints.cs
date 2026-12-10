using Microsoft.AspNetCore.Routing;
using SipatOnline.Engagement.Endpoints.Chat;
using SipatOnline.Engagement.Endpoints.Comments;
using SipatOnline.Engagement.Endpoints.Help;

namespace SipatOnline.Engagement.Endpoints;

/// <summary>The routes of the Engagement module. The host maps them with one call; they move here as each area becomes ports.</summary>
public static class EngagementEndpoints
{
    public static IEndpointRouteBuilder MapEngagementEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapCommentEndpoints();
        endpoints.MapHelpEndpoints();
        endpoints.MapChatEndpoints();
        return endpoints;
    }
}
