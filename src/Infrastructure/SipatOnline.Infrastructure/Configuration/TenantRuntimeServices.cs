using Microsoft.Extensions.DependencyInjection;

namespace SipatOnline.Infrastructure.Configuration;

internal static class TenantRuntimeServices
{
    public static IServiceCollection AddTenantRuntime(this IServiceCollection services)
    {
        services.AddOptions<TenantRuntimeOptions>().BindConfiguration(TenantRuntimeOptions.SectionName)
            .Validate(options => options.HasFirstCompanyOrNone, "The first tenant ID, key and name must be configured together (or all left out).")
            .Validate(options => options.HasBaseDomain, "A valid tenant base domain must be configured.")
            .Validate(options => options.HasPlatformHost, "A platform host distinct from the tenant base domain must be configured.")
            .ValidateOnStart();
        return services;
    }
}
