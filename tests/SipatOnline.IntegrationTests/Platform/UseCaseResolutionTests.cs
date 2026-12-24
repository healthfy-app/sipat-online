using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Platform;

/// <summary>Every use case of the product comes out of the Api's container as the routes ask for it. Needs no database.</summary>
public sealed class UseCaseResolutionTests
{
    [Fact]
    public async Task Every_use_case_resolves_from_the_api()
    {
        await using var factory = new SipatOnlineApiFactory();
        using var scope = factory.Services.CreateScope();
        var useCases = ProductAssemblies()
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type is { IsClass: true, IsAbstract: false })
            .SelectMany(type => type.GetInterfaces()
                .Where(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IUseCase<,>))
                .Select(contract => (Type: type, Contract: contract)))
            .ToList();

        Assert.NotEmpty(useCases);
        Assert.All(useCases, useCase => Assert.IsType(useCase.Type, scope.ServiceProvider.GetRequiredService(useCase.Contract)));
    }

    // the Api and every product assembly it reaches
    private static IEnumerable<Assembly> ProductAssemblies()
    {
        var found = new Dictionary<string, Assembly>(StringComparer.Ordinal);
        var pending = new Queue<Assembly>([typeof(Program).Assembly]);
        while (pending.TryDequeue(out var assembly))
        {
            if (!found.TryAdd(assembly.GetName().Name!, assembly)) continue;
            foreach (var reference in assembly.GetReferencedAssemblies())
            {
                if (reference.Name!.StartsWith("SipatOnline.", StringComparison.Ordinal)) pending.Enqueue(Assembly.Load(reference));
            }
        }

        return found.Values;
    }
}
