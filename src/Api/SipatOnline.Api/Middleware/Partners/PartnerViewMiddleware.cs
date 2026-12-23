using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Infrastructure.Adapters;
using SipatOnline.Infrastructure.Configuration;
using SipatOnline.Infrastructure.Context;
using SipatOnline.Tenancy.Application.Partners;

namespace SipatOnline.Api.Middleware.Partners;

/// <summary>
/// The operation sees a partner's panel as the partner sees it: at its own address, with the partner header, and only
/// reading. The header anywhere else, or on a request that would change something, is refused.
/// </summary>
internal sealed class PartnerViewMiddleware(RequestDelegate next)
{
    private const string HeaderName = "X-Sipat-Partner";

    public async Task InvokeAsync(
        HttpContext context,
        IRequestTenantContext tenantContext,
        IPartnerDirectory partners,
        IOptions<TenantRuntimeOptions> options)
    {
        if (!context.Request.Headers.TryGetValue(HeaderName, out var header))
        {
            await next(context);
            return;
        }

        if (!options.Value.IsPlatformHost(context.Request.Host.Host) || !IsReadingThePanel(context.Request) || !IsOperation(context.User) ||
            tenantContext.CurrentTenantId is not null || PartnerOf(header) is not { } partner)
        {
            await RejectAsync(context, StatusCodes.Status403Forbidden, "Visão de parceiro não autorizada.");
            return;
        }

        if (!await partners.ExistsAsync(partner, context.RequestAborted))
        {
            await RejectAsync(context, StatusCodes.Status404NotFound, "Parceiro não encontrado.");
            return;
        }

        tenantContext.SetPartnerPortal(partner);
        await next(context);
    }

    private static bool IsReadingThePanel(HttpRequest request) =>
        HttpMethods.IsGet(request.Method) && request.Path.StartsWithSegments("/api/partner");

    private static bool IsOperation(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated is true && user.IsInRole(PlatformRoles.PlatformOperator) &&
        !user.HasClaim(claim => claim.Type == TenantClaimsPrincipalFactory.TenantIdClaimType);

    private static TenantId? PartnerOf(StringValues header) =>
        header.Count == 1 && Guid.TryParse(header[0], out var partner) && partner != Guid.Empty ? new TenantId(partner) : null;

    private static Task RejectAsync(HttpContext context, int status, string message)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(new { title = message }, context.RequestAborted);
    }
}
