using System.Reflection;

namespace SipatOnline.ArchitectureTests;

public sealed class ModuleDependencyTests
{
    private static readonly string[] Modules = ["Identity", "Tenancy", "Sipats", "Engagement", "Learning"];

    /// <summary>
    /// What still reaches the inside of another module. A line leaves with the crossing, and a new one is a new line here, at
    /// the reviewer's sight: what a module needs of another goes in the other's contracts.
    /// </summary>
    private static readonly string[] Crossings =
    [
        // the comments and the likes read the days and the videos they are about
        "Engagement.Infrastructure → Learning.Application",
        "Engagement.Infrastructure → Learning.Domain",
        // who arrives in a company, or moves in it, is given its trainings; a person's data is given or erased whole
        "Identity.Infrastructure → Engagement.Domain",
        "Identity.Infrastructure → Learning.Application",
        "Identity.Infrastructure → Tenancy.Application",
        // a ready training is made through the Sipats module, which keeps the trainings' own record (ADR 0002)
        "Learning.Infrastructure → Sipats.Application",
        "Learning.Infrastructure → Sipats.Domain",
    ];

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

    /// <summary>A module meets another only through its contracts (P8).</summary>
    [Fact]
    public void Modules_meet_only_through_contracts()
    {
        var found = Modules
            .SelectMany(module => new[] { "Domain", "Application", "Infrastructure", "Endpoints" }.Select(layer => $"{module}.{layer}"))
            .SelectMany(from => References($"SipatOnline.{from}")
                .Where(to => Modules.Any(other => !from.StartsWith($"{other}.", StringComparison.Ordinal) && to.StartsWith($"SipatOnline.{other}.", StringComparison.Ordinal)))
                .Where(to => !to.EndsWith(".Contracts", StringComparison.Ordinal))
                .Select(to => $"{from} → {to["SipatOnline.".Length..]}"))
            .Order(StringComparer.Ordinal);

        Assert.Equal(Crossings.Order(StringComparer.Ordinal), found);
    }

    /// <summary>Whoever uses a module's contracts gets nothing else of it with them.</summary>
    [Fact]
    public void Contracts_reference_only_the_shared_domain() =>
        Assert.All(
            References("SipatOnline.Learning.Contracts").Where(name => name.StartsWith("SipatOnline.", StringComparison.Ordinal)),
            name => Assert.Equal("SipatOnline.BuildingBlocks.Domain", name));

    /// <summary>What every module uses knows no module, no database and no host.</summary>
    [Fact]
    public void BuildingBlocks_reference_no_module_infrastructure_or_api()
    {
        var forbiddenDependencies = Modules
            .SelectMany(module => new[] { $"SipatOnline.{module}.Domain", $"SipatOnline.{module}.Application" })
            .Concat(["SipatOnline.Infrastructure", "SipatOnline.Api"])
            .ToArray();

        AssertDoesNotReference("SipatOnline.BuildingBlocks.Domain", forbiddenDependencies);
        AssertDoesNotReference("SipatOnline.BuildingBlocks.Application", forbiddenDependencies);
        AssertDoesNotReference("SipatOnline.BuildingBlocks.Endpoints", forbiddenDependencies);
    }

    private static void AssertDoesNotReference(string assemblyName, params string[] forbiddenDependencies)
    {
        var referencedAssemblyNames = References(assemblyName).ToHashSet(StringComparer.Ordinal);

        foreach (var dependency in forbiddenDependencies)
        {
            Assert.DoesNotContain(dependency, referencedAssemblyNames);
        }
    }

    private static IEnumerable<string> References(string assemblyName) =>
        Assembly.Load(assemblyName).GetReferencedAssemblies().Select(reference => reference.Name!);
}
