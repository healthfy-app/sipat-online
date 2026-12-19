using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Infrastructure.Adapters;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Tenancy.Application.Branding;

namespace SipatOnline.Api;

/// <summary>
/// The operation sees a partner's panel as the partner sees it: at its own address, with the partner header, and only
/// reading. The header anywhere else, or on a request that would change something, is refused.
/// </summary>
public sealed class PartnerViewMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Sipat-Partner";

    public async Task InvokeAsync(HttpContext context, IRequestTenantContext tenantContext, PlatformDbContext db,
        IOptions<TenantRuntimeOptions> options)
    {
        if (!context.Request.Headers.TryGetValue(HeaderName, out var header))
        {
            await next(context);
            return;
        }

        if (!options.Value.IsPlatformHost(context.Request.Host.Host) || !HttpMethods.IsGet(context.Request.Method) ||
            !context.Request.Path.StartsWithSegments("/api/partner") ||
            context.User.Identity?.IsAuthenticated is not true || !context.User.IsInRole(PlatformRoles.PlatformOperator) ||
            context.User.HasClaim(claim => claim.Type == TenantClaimsPrincipalFactory.TenantIdClaimType) ||
            tenantContext.CurrentTenantId is not null ||
            header.Count != 1 || !Guid.TryParse(header[0], out var partner) || partner == Guid.Empty)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { title = "Visão de parceiro não autorizada." }, context.RequestAborted);
            return;
        }

        if (!await db.Tenants.Partners().AsNoTracking().AnyAsync(tenant => tenant.Id == partner, context.RequestAborted))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await context.Response.WriteAsJsonAsync(new { title = "Parceiro não encontrado." }, context.RequestAborted);
            return;
        }

        tenantContext.SetPartnerPortal(new TenantId(partner));
        await next(context);
    }
}
