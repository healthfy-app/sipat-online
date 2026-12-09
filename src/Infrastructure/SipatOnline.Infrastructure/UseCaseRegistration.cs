using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Infrastructure;

/// <summary>Puts every use case of an assembly in the container, one per request, by its own name and by its interface.</summary>
public static class UseCaseRegistration
{
    public static IServiceCollection AddUseCases(this IServiceCollection services, Assembly assembly)
    {
        foreach (var type in assembly.GetTypes().Where(type => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }))
        {
            var contracts = type.GetInterfaces()
                .Where(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IUseCase<,>))
                .ToList();
            if (contracts.Count == 0) continue;
            services.AddScoped(type);
            // the interface hands out the same instance the request already has
            foreach (var contract in contracts) services.AddScoped(contract, provider => provider.GetRequiredService(type));
        }

        return services;
    }
}
