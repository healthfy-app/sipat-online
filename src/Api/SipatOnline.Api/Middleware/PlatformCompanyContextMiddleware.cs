using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Infrastructure.Adapters;
using SipatOnline.Infrastructure.Configuration;
using SipatOnline.Infrastructure.Context;
using SipatOnline.Tenancy.Application.Visits;

namespace SipatOnline.Api.Middleware;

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
        IUseCase<VisitCompanyCommand, Done> visitCompany,
        IOptions<TenantRuntimeOptions> options)
    {
        if (!context.Request.Headers.TryGetValue(HeaderName, out var header))
        {
            if (AsksForNoCompany(context, options.Value))
            {
                await RejectAsync(context, StatusCodes.Status403Forbidden, "Selecione uma empresa para administrar.");
                return;
            }

            await next(context);
            return;
        }

        var partner = tenantContext.PartnerPortalId;
        if (partner is null && !(options.Value.IsPlatformHost(context.Request.Host.Host) && IsOfTheAdministration(context.Request.Path) &&
            IsOperation(context.User) && CompanyOf(header) is not null))
        {
            await RejectAsync(context, StatusCodes.Status403Forbidden, "Contexto de empresa não autorizado.");
            return;
        }

        // for the manager of a partner, anything out of place is a company that is not there
        if (CompanyOf(header) is not { } company || (partner is { } owner && !IsManagerOf(owner, context.User)) ||
            !(await visitCompany.HandleAsync(new VisitCompanyCommand(company, partner), context.RequestAborted)).IsSuccess)
        {
            await RejectAsync(context, StatusCodes.Status404NotFound, "Empresa ativa não encontrada.");
            return;
        }

        if (partner is null)
        {
            tenantContext.SetCurrentTenant(company);
        }
        else
        {
            tenantContext.EnterCompanyOfPartner(company);
        }

        await next(context);
    }

    /// <summary>The operation at its own address, asking what only exists inside a company.</summary>
    private static bool AsksForNoCompany(HttpContext context, TenantRuntimeOptions options) =>
        options.IsPlatformHost(context.Request.Host.Host) && context.Request.Path.StartsWithSegments("/api/admin") &&
        context.User.IsInRole(PlatformRoles.PlatformOperator);

    private static bool IsOfTheAdministration(PathString path) =>
        path.StartsWithSegments("/api/admin") ||
        path.StartsWithSegments("/api/tenant/branding") ||
        path.StartsWithSegments("/api/tenant/certificate-template");

    private static bool IsOperation(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated is true && user.IsInRole(PlatformRoles.PlatformOperator) &&
        !user.HasClaim(claim => claim.Type == TenantClaimsPrincipalFactory.TenantIdClaimType);

    private static bool IsManagerOf(TenantId partner, ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated is true && user.IsInRole(PlatformRoles.PartnerManager) &&
        user.FindFirstValue(TenantClaimsPrincipalFactory.TenantIdClaimType) == partner.Value.ToString();

    private static TenantId? CompanyOf(StringValues header) =>
        header.Count == 1 && Guid.TryParse(header[0], out var company) && company != Guid.Empty ? new TenantId(company) : null;

    private static Task RejectAsync(HttpContext context, int status, string message)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(new { title = message }, context.RequestAborted);
    }
}
