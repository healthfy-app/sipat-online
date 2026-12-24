using Microsoft.Extensions.Options;
using SipatOnline.Api.Hosting.Health;
using SipatOnline.Api.Middleware.Partners;
using SipatOnline.Infrastructure.Configuration;
using SipatOnline.Infrastructure.Context;
using SipatOnline.Tenancy.Application.Addresses;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Api.Middleware;

/// <summary>
/// Whose request it is, by the address it came to: the operation's own, a company's or a partner's. Any other address, an
/// inactive company or a door that does not exist there is answered as a company that is not found.
/// </summary>
internal sealed class TenantResolutionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(
        HttpContext context,
        IRequestTenantContext tenantContext,
        ITenantAddresses addresses,
        IOptions<TenantRuntimeOptions> tenantOptions,
        IWebHostEnvironment environment)
    {
        var request = context.Request;
        if (IsOfNoTenant(request.Path, environment) || tenantOptions.Value.IsPlatformHost(request.Host.Host))
        {
            await next(context);
            return;
        }

        // the operation's routes are only at its own address
        var tenant = request.Path.StartsWithSegments("/api/platform", StringComparison.OrdinalIgnoreCase) ||
            tenantOptions.Value.SubdomainOf(request.Host.Host) is not { } subdomain
                ? null
                : await addresses.OwnerOfAsync(subdomain, context.RequestAborted);
        if (tenant?.Kind == TenantKind.Partner) PartnerDoors.TakeCompanyOfTheScreen(request);
        if (tenant is null || (tenant.Kind == TenantKind.Partner && !PartnerDoors.AreOpenTo(request)))
        {
            await ErrorResults.Problem(AccessErrors.CompanyNotFound).ExecuteAsync(context);
            return;
        }

        if (tenant.Kind == TenantKind.Partner)
        {
            tenantContext.SetPartnerPortal(tenant.Id);
        }
        else
        {
            tenantContext.SetCurrentTenant(tenant.Id);
        }

        await next(context);
    }

    private static bool IsOfNoTenant(PathString path, IWebHostEnvironment environment) =>
        HealthEndpoints.IsHealth(path) ||
        (environment.IsDevelopment() && path.StartsWithSegments("/openapi", StringComparison.OrdinalIgnoreCase));
}
