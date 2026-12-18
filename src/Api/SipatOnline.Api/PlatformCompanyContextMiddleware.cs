using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Identity.Infrastructure.Adapters;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Api;

/// <summary>
/// Whoever works inside a company that is not theirs, by the company header: the operation, at its own address, inside any
/// active company; and the manager of a partner, at the partner's address, inside an active company of that partner only.
/// The partner's link is read from the database at every request, so a company taken from the partner closes at once.
/// </summary>
public sealed class PlatformCompanyContextMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Sipat-Company";

    public async Task InvokeAsync(
        HttpContext context,
        IRequestTenantContext tenantContext,
        ITenantStore tenantStore,
        PlatformDbContext db,
        IOptions<TenantRuntimeOptions> options)
    {
        var hasHeader = context.Request.Headers.TryGetValue(HeaderName, out var companyHeader);
        if (hasHeader && tenantContext.PartnerPortalId is { } partner)
        {
            await PartnerAsync(context, tenantContext, db, partner, companyHeader);
            return;
        }

        var platformHost = options.Value.IsPlatformHost(context.Request.Host.Host);
        var tenantAdministration = context.Request.Path.StartsWithSegments("/api/admin") ||
            context.Request.Path.StartsWithSegments("/api/tenant/branding") ||
            context.Request.Path.StartsWithSegments("/api/tenant/certificate-template");

        if (hasHeader)
        {
            if (!platformHost || !tenantAdministration ||
                context.User.Identity?.IsAuthenticated is not true ||
                !context.User.IsInRole(PlatformRoles.PlatformOperator) ||
                context.User.HasClaim(claim => claim.Type == TenantClaimsPrincipalFactory.TenantIdClaimType) ||
                companyHeader.Count != 1 || !Guid.TryParse(companyHeader[0], out var companyId) ||
                companyId == Guid.Empty)
            {
                await RejectAsync(context, StatusCodes.Status403Forbidden, "Contexto de empresa não autorizado.");
                return;
            }

            var tenant = await tenantStore.FindAsync(new TenantId(companyId), context.RequestAborted);
            if (tenant is null || !tenant.IsActive || tenant.Kind != TenantKind.Company)
            {
                await RejectAsync(context, StatusCodes.Status404NotFound, "Empresa ativa não encontrada.");
                return;
            }

            tenantContext.SetCurrentTenant(tenant.Id);
            await CompanyEntries.WriteAsync(context, tenant.Id, "operation", null);
        }
        else if (platformHost && context.Request.Path.StartsWithSegments("/api/admin") &&
                 context.User.IsInRole(PlatformRoles.PlatformOperator))
        {
            await RejectAsync(context, StatusCodes.Status403Forbidden, "Selecione uma empresa para administrar.");
            return;
        }

        await next(context);
    }

    // the manager of the partner of this address, inside one of its companies; anything else is a company that is not there
    private async Task PartnerAsync(HttpContext context, IRequestTenantContext tenantContext, PlatformDbContext db,
        TenantId partner, StringValues companyHeader)
    {
        var signedIn = context.User.Identity?.IsAuthenticated is true &&
            context.User.IsInRole(PlatformRoles.PartnerManager) &&
            context.User.FindFirstValue(TenantClaimsPrincipalFactory.TenantIdClaimType) == partner.Value.ToString();
        if (!signedIn || companyHeader.Count != 1 || !Guid.TryParse(companyHeader[0], out var companyId) || companyId == Guid.Empty ||
            !await db.Tenants.Companies().AsNoTracking().AnyAsync(company =>
                company.Id == companyId && company.IsActive && company.PartnerId == partner.Value &&
                db.Tenants.Any(owner => owner.Id == partner.Value && owner.IsActive), context.RequestAborted))
        {
            await RejectAsync(context, StatusCodes.Status404NotFound, "Empresa ativa não encontrada.");
            return;
        }

        var company = new TenantId(companyId);
        tenantContext.EnterCompanyOfPartner(company);
        context.User.AddIdentity(new ClaimsIdentity([new Claim(ClaimTypes.Role, PlatformRoles.ActingPartner)], "partner"));
        await CompanyEntries.WriteAsync(context, company, "partner", partner);
        await next(context);
    }

    private static Task RejectAsync(HttpContext context, int status, string message)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(new { title = message }, context.RequestAborted);
    }
}
