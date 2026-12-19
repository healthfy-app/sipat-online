using System.Security.Claims;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure;
using SipatOnline.Identity.Infrastructure.Adapters;

namespace SipatOnline.Api;

public sealed class TenantAuthorizationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(
        HttpContext context,
        ITenantContext tenantContext,
        IOptions<TenantRuntimeOptions> tenantOptions)
    {
        if (context.User.Identity?.IsAuthenticated is true)
        {
            var tenantClaim = context.User.FindFirstValue(TenantClaimsPrincipalFactory.TenantIdClaimType);
            var requestHost = context.Request.Host.Host.TrimEnd('.').ToLowerInvariant();
            if (tenantOptions.Value.IsPlatformHost(requestHost) &&
                string.IsNullOrWhiteSpace(tenantClaim) &&
                context.User.IsInRole(PlatformRoles.PlatformOperator))
            {
                if (tenantContext.CurrentTenantId is not null &&
                    !context.Request.Headers.ContainsKey(PlatformCompanyContextMiddleware.HeaderName))
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return;
                }
                await next(context);
                return;
            }

            // at a partner's address the session is the partner's, also while its manager works inside one of its companies
            if (!Guid.TryParse(tenantClaim, out var authenticatedTenantId) ||
                (tenantContext.PartnerPortalId ?? tenantContext.CurrentTenantId) is not { IsEmpty: false } currentTenantId ||
                currentTenantId.Value != authenticatedTenantId)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new
                {
                    title = "A sessão não pertence a esta empresa."
                }, context.RequestAborted);
                return;
            }
        }

        await next(context);
    }
}
