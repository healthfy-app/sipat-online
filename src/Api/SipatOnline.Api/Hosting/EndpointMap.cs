using SipatOnline.Api.Endpoints.ClientError;
using SipatOnline.Api.Endpoints.WebVitals;
using SipatOnline.Api.Hosting.Health;
using SipatOnline.Engagement.Endpoints;
using SipatOnline.Identity.Endpoints;
using SipatOnline.Learning.Endpoints;
using SipatOnline.Sipats.Endpoints;
using SipatOnline.Tenancy.Endpoints;

namespace SipatOnline.Api.Hosting;

/// <summary>Every route of the API: the host's own and, with one call each, the modules'.</summary>
internal static class EndpointMap
{
    public static WebApplication MapSipatEndpoints(this WebApplication app)
    {
        if (app.Environment.IsDevelopment()) app.MapOpenApi();
        app.MapSipatHealthChecks();
        app.MapClientErrorEndpoints();
        app.MapWebVitalsEndpoints();
        app.MapIdentityModuleEndpoints();
        app.MapTenancyEndpoints();
        app.MapSipatsEndpoints();
        app.MapLearningEndpoints();
        app.MapEngagementEndpoints();
        return app;
    }
}
