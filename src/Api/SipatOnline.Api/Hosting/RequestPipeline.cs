using Serilog;
using SipatOnline.Api.Hosting.Health;
using SipatOnline.Api.Middleware;
using SipatOnline.Api.Middleware.Partners;

namespace SipatOnline.Api.Hosting;

/// <summary>What every request crosses before its route, in this order: each step counts on the ones before it.</summary>
internal static class RequestPipeline
{
    public static WebApplication UseSipatPipeline(this WebApplication app)
    {
        app.UseForwardedHeaders();
        app.UseExceptionHandler();
        // /health is asked over plain http inside the machine (the container's health check): it is never sent to https, which
        // only logged "Failed to determine the https port for redirect" once per deploy. nginx already sends people to https.
        app.UseWhen(context => !HealthEndpoints.IsHealth(context.Request.Path), branch => branch.UseHttpsRedirection());
        app.UseSerilogRequestLogging();
        // right inside the request log: a request the person abandoned is logged as 499 (Information), not as a 500 error
        app.UseMiddleware<ClientAbortMiddleware>();
        app.UseRouting();
        app.UseMiddleware<TenantResolutionMiddleware>();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseMiddleware<PlatformCompanyContextMiddleware>();
        app.UseMiddleware<TenantAuthorizationMiddleware>();
        app.UseMiddleware<PartnerViewMiddleware>();
        app.UseMiddleware<PartnerGateMiddleware>();
        app.UseMiddleware<ClosedCompanyMiddleware>();
        app.UseMiddleware<ObservabilityContextMiddleware>();
        app.UseAuthorization();
        app.UseMiddleware<ApiAntiforgeryMiddleware>();
        return app;
    }
}
