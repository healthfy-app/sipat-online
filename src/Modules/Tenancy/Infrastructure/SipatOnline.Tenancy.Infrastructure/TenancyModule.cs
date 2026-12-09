using FluentValidation;
using SipatOnline.BuildingBlocks.Application;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure;
using SipatOnline.Tenancy.Application.Appearance;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Infrastructure.Adapters;
using SipatOnline.Tenancy.Infrastructure.Persistence;

namespace SipatOnline.Tenancy.Infrastructure;

/// <summary>What the Tenancy module puts in the container: its use cases, its ports and, from its settings, its options.</summary>
public static class TenancyModule
{
    public static IServiceCollection AddTenancyModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<TenancyOptions>()
            .Bind(configuration.GetSection(TenancyOptions.SectionName))
            .Validate(options => options.HostCacheLifetime > TimeSpan.Zero,
                $"{TenancyOptions.SectionName}:{nameof(TenancyOptions.HostCacheLifetime)} must be greater than zero.")
            .ValidateOnStart();
        services.AddSingleton<TenantHostCache>();
        services.AddSingleton<IPlatformHost, PlatformHost>();
        services.AddScoped<ITenantStore, EfTenantStore>();
        services.AddScoped<ICompanyPlans, EfCompanyPlans>();
        services.AddScoped<ICompanySettingsStore, EfCompanySettingsStore>();
        services.AddScoped<ICompanyBrandingQueries, EfCompanyBrandingQueries>();
        services.AddScoped<ICompanyAppearanceStore, EfCompanyAppearanceStore>();
        services.AddScoped<ICompanyImages, EfCompanyImages>();
        services.AddScoped<ILogoValidator, PngLogo>();
        services.AddScoped<IValidator<UpdateTenantBrandingRequest>, UpdateTenantBrandingRequestValidator>();
        services.AddUseCases(typeof(ListCompanies).Assembly);
        return services;
    }
}
