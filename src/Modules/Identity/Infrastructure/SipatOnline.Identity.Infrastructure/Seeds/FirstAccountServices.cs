using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Seeds;

/// <summary>The accounts the platform starts with. The order matters: the profiles, who has them, and the rule that came later.</summary>
internal static class FirstAccountServices
{
    public static IServiceCollection AddFirstAccounts(this IServiceCollection services)
    {
        services.AddOptions<BootstrapAdminOptions>().BindConfiguration(BootstrapAdminOptions.SectionName)
            .Validate(options => options.IsLeftOut || options.IsComplete, "Bootstrap admin login, display name, and password must be configured together.")
            .ValidateOnStart();
        services.AddOptions<PlatformOperatorOptions>().BindConfiguration(PlatformOperatorOptions.SectionName)
            .Validate(options => options.NamesWhoseThePasswordIs, "A platform operator password requires a login and display name.")
            .ValidateOnStart();
        services.AddScoped<SeededAccounts>();
        services.AddScoped<IDatabaseSeed, RolesSeed>();
        services.AddScoped<IDatabaseSeed, FirstAdministratorSeed>();
        services.AddScoped<IDatabaseSeed, PlatformOperatorsSeed>();
        services.AddScoped<IDatabaseSeed, AdministratorsTakeTrainingsSeed>();
        return services;
    }
}
