using System.Diagnostics;
using System.Security.Claims;
using Serilog;
using Serilog.Context;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Api.Middleware;

/// <summary>
/// Tags the request span and every log line of the request with the company and the user id.
/// Only ids: never the password, the login (matrícula) or any token.
/// </summary>
internal sealed class ObservabilityContextMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext, IDiagnosticContext diagnosticContext)
    {
        var tenantId = tenantContext.CurrentTenantId is { IsEmpty: false } tenant
            ? tenant.Value.ToString("D")
            : null;
        var userId = context.User.Identity?.IsAuthenticated is true
            ? context.User.FindFirstValue(ClaimTypes.NameIdentifier)
            : null;

        var activity = Activity.Current;
        if (tenantId is not null)
        {
            activity?.SetTag("sipat.tenant.id", tenantId);
            diagnosticContext.Set("TenantId", tenantId);
        }

        if (userId is not null)
        {
            activity?.SetTag("enduser.id", userId);
            diagnosticContext.Set("UserId", userId);
        }

        using (tenantId is null ? null : LogContext.PushProperty("TenantId", tenantId))
        using (userId is null ? null : LogContext.PushProperty("UserId", userId))
        {
            await next(context);
        }
    }
}
