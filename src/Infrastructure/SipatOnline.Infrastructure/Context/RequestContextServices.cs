using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Infrastructure.Context;

/// <summary>What a request says of itself: the company of its address, who signed in and the hour it is.</summary>
internal static class RequestContextServices
{
    public static IServiceCollection AddRequestContext(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddSingleton(TimeProvider.System);
        services.AddMemoryCache();
        services.AddScoped<RequestTenantContext>();
        services.AddScoped<ITenantContext>(provider => provider.GetRequiredService<RequestTenantContext>());
        services.AddScoped<IRequestTenantContext>(provider => provider.GetRequiredService<RequestTenantContext>());
        services.AddScoped<ICurrentActor, HttpCurrentActor>();
        return services;
    }
}
