using System.Reflection;

namespace SipatOnline.ArchitectureTests;

public sealed class ModuleDependencyTests
{
    [Fact]
    public void DomainModules_DoNotDependOnOuterLayers()
    {
        var forbiddenDependencies = new[]
        {
            "SipatOnline.Identity.Application",
            "SipatOnline.Tenancy.Application",
            "SipatOnline.Infrastructure",
            "SipatOnline.Api"
        };

        AssertDoesNotReference("SipatOnline.Identity.Domain", forbiddenDependencies);
        AssertDoesNotReference("SipatOnline.Tenancy.Domain", forbiddenDependencies);
        AssertDoesNotReference("SipatOnline.Sipats.Domain", forbiddenDependencies);
        AssertDoesNotReference("SipatOnline.Learning.Domain", forbiddenDependencies);
        AssertDoesNotReference("SipatOnline.Engagement.Domain", forbiddenDependencies);
    }

    [Fact]
    public void ApplicationModules_DoNotDependOnInfrastructureOrApi()
    {
        var forbiddenDependencies = new[]
        {
            "SipatOnline.Infrastructure",
            "SipatOnline.Api"
        };

        AssertDoesNotReference("SipatOnline.Identity.Application", forbiddenDependencies);
        AssertDoesNotReference("SipatOnline.Tenancy.Application", forbiddenDependencies);
        AssertDoesNotReference("SipatOnline.Sipats.Application", forbiddenDependencies);
        AssertDoesNotReference("SipatOnline.Learning.Application", forbiddenDependencies);
        AssertDoesNotReference("SipatOnline.Engagement.Application", forbiddenDependencies);
    }

    [Fact]
    public void Infrastructure_DoesNotDependOnApi()
    {
        AssertDoesNotReference("SipatOnline.Infrastructure", "SipatOnline.Api");
    }

    /// <summary>
    /// A module's layers point one way: the routes know the use cases and not the database, the use cases know neither,
    /// and the database side knows no route and no host.
    /// </summary>
    [Theory]
    [InlineData("Tenancy")]
    [InlineData("Sipats")]
    [InlineData("Identity")]
    [InlineData("Engagement")]
    [InlineData("Learning")]
    public void Module_layers_point_one_way(string module)
    {
        AssertDoesNotReference($"SipatOnline.{module}.Application",
            $"SipatOnline.{module}.Infrastructure", $"SipatOnline.{module}.Endpoints", "SipatOnline.Infrastructure");
        AssertDoesNotReference($"SipatOnline.{module}.Endpoints",
            "SipatOnline.Infrastructure", $"SipatOnline.{module}.Infrastructure", "SipatOnline.Api");
        AssertDoesNotReference($"SipatOnline.{module}.Infrastructure",
            "SipatOnline.Api", $"SipatOnline.{module}.Endpoints");
    }

    /// <summary>What every module uses knows no module, no database and no host.</summary>
    [Fact]
    public void BuildingBlocks_reference_no_module_infrastructure_or_api()
    {
        string[] modules = ["Identity", "Tenancy", "Sipats", "Engagement", "Learning"];
        var forbiddenDependencies = modules
            .SelectMany(module => new[] { $"SipatOnline.{module}.Domain", $"SipatOnline.{module}.Application" })
            .Concat(["SipatOnline.Infrastructure", "SipatOnline.Api"])
            .ToArray();

        AssertDoesNotReference("SipatOnline.BuildingBlocks.Domain", forbiddenDependencies);
        AssertDoesNotReference("SipatOnline.BuildingBlocks.Application", forbiddenDependencies);
        AssertDoesNotReference("SipatOnline.BuildingBlocks.Endpoints", forbiddenDependencies);
    }

    private static void AssertDoesNotReference(string assemblyName, params string[] forbiddenDependencies)
    {
        var assembly = Assembly.Load(assemblyName);
        var referencedAssemblyNames = assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var dependency in forbiddenDependencies)
        {
            Assert.DoesNotContain(dependency, referencedAssemblyNames);
        }
    }
}
