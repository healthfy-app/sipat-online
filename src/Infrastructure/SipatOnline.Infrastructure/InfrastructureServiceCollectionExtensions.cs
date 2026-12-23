using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure.Configuration;
using SipatOnline.Infrastructure.Context;
using SipatOnline.Infrastructure.Paces;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Retention;
using SipatOnline.Infrastructure.Security;

namespace SipatOnline.Infrastructure;

/// <summary>What every module stands on: the addresses, the database, the keys, who asks and from where, and the doors they may go through.</summary>
public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddSipatInfrastructure(this IServiceCollection services)
    {
        services.AddTenantRuntime();
        services.AddDatabase();
        services.AddKeyRing();
        services.AddRequestContext();
        services.AddAuthorization(AccessPolicies.Add);
        services.AddWritingPace();
        services.AddRetention();
        return services;
    }
}
