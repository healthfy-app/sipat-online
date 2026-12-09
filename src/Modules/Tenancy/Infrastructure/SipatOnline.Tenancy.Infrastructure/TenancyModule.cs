using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Application.Provisioning;
using SipatOnline.Tenancy.Infrastructure.Persistence;

namespace SipatOnline.Tenancy.Infrastructure;

/// <summary>What the Tenancy module puts in the container: its use cases, its ports and, from its settings, its options.</summary>
public static class TenancyModule
{
    public static IServiceCollection AddTenancyModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<TenantHostCache>();
        services.AddScoped<ITenantStore, EfTenantStore>();
        services.AddScoped<ICompanyPlans, EfCompanyPlans>();
        services.AddScoped<TenantProvisioningService>();
        services.AddScoped<TenantBrandingService>();
        services.AddScoped<IValidator<UpdateTenantBrandingRequest>, UpdateTenantBrandingRequestValidator>();
        services.AddUseCases(typeof(TenantProvisioningService).Assembly);
        return services;
    }
}
