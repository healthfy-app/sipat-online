using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Application.Platform;

namespace SipatOnline.Identity.Infrastructure.Platform;

/// <summary>What the operation sees and changes of the people of every company.</summary>
internal static class PlatformDirectoryServices
{
    public static IServiceCollection AddPlatformDirectory(this IServiceCollection services)
    {
        services.AddScoped<IPlatformCompanyQueries, EfPlatformCompanyQueries>();
        services.AddScoped<IUnitPlaceStore, EfUnitPlaceStore>();
        services.AddScoped<IPlatformUserQueries, EfPlatformUserQueries>();
        services.AddScoped<IPlatformOperatorStore, EfPlatformOperatorStore>();
        services.AddScoped<IPlatformEmployeeQueries, EfPlatformEmployeeQueries>();
        services.AddScoped<EmployeeLessonProgress>();
        services.AddScoped<PlatformOperatorCheck>();
        return services;
    }
}
