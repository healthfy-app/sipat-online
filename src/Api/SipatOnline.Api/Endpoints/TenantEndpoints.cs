using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Api.Endpoints;

public static class TenantEndpoints
{
    public static IEndpointRouteBuilder MapTenantEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tenant")
            .WithTags("Tenant");

        group.MapGet("/branding", async (
            HttpContext context,
            ITenantContext tenantContext,
            IOptions<TenantRuntimeOptions> tenantOptions,
            TenantBrandingService brandingService,
            PlatformDbContext db,
            CancellationToken cancellationToken) =>
        {
            var platformHost = tenantOptions.Value.IsPlatformHost(context.Request.Host.Host);
            if (platformHost && tenantContext.CurrentTenantId is null)
            {
                var branding = TenantBranding.Default;
                return Results.Ok(new TenantBrandingResponse(
                    "platform",
                    "SIPAT Online",
                    null,
                    branding.PrimaryColor.Value,
                    branding.SecondaryColor.Value,
                    null,
                    PlatformPortal: true));
            }

            var found = await brandingService.GetAsync(cancellationToken);
            if (!found.IsSuccess) return ToProblem(found.Error);
            // the plan and what the operation turned off for the company, in one question to the database
            var company = await db.Tenants.AsNoTracking().Where(item => item.Key == found.Value.TenantKey)
                .Select(item => new { item.Plan, item.Avatar3dDisabled }).SingleOrDefaultAsync(cancellationToken);
            // the operator inside a company: the look is the company's, the address is still the operation's
            var result = new { Value = found.Value with { PlatformPortal = platformHost, Avatar3d = company is { Avatar3dDisabled: false } } };

            // logo e cores da empresa são do plano Ouro em diante: nos outros planos o portal usa a identidade padrão
            if (company is { Plan: var value } && Enum.IsDefined(typeof(CompanyPlan), value) && !CompanyCapabilities.For((CompanyPlan)value).CustomBranding)
            {
                var standard = TenantBranding.Default;
                return Results.Ok(result.Value with
                {
                    LogoReference = null,
                    PrimaryColor = standard.PrimaryColor.Value,
                    SecondaryColor = standard.SecondaryColor.Value,
                    BannerReference = null
                });
            }

            // o banner de entrada fica fora do domínio: só informamos o endereço quando existe
            var banner = await db.Tenants.AsNoTracking()
                .Where(item => item.Key == result.Value.TenantKey && item.PortalBannerData != null)
                .Select(item => new { item.Key, Length = item.PortalBannerData!.Length })
                .SingleOrDefaultAsync(cancellationToken);
            return Results.Ok(banner is null
                ? result.Value
                : result.Value with { BannerReference = TenantBannerReference.For(banner.Key, banner.Length) });
        })
        .AllowAnonymous()
        .WithName("GetTenantBranding");

        group.MapPut("/branding", async (
            UpdateTenantBrandingRequest request,
            HttpContext context,
            TenantBrandingService brandingService,
            TenantPlanService plans,
            CancellationToken cancellationToken) =>
        {
            if (!(await plans.CapabilitiesAsync(cancellationToken)).CustomBranding)
                return PlanGate.Refused(PlanFeature.Branding, "Logo e cores da empresa estão disponíveis a partir do plano Ouro.", "tenant.branding.unavailable");
            var result = await brandingService.UpdateAsync(request, cancellationToken);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : ToProblem(result.Error);
        })
        .RequireAuthorization("ManageCompany")
        .WithName("UpdateTenantBranding");

        return endpoints;
    }

    private static IResult ToProblem(DomainError error)
    {
        var statusCode = error.Code switch
        {
            "tenant.branding.forbidden" => StatusCodes.Status403Forbidden,
            "tenant.not_found" => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status400BadRequest
        };

        return Results.Problem(
            statusCode: statusCode,
            title: error.Code,
            detail: error.Message,
            extensions: new Dictionary<string, object?> { ["code"] = error.Code });
    }

}
