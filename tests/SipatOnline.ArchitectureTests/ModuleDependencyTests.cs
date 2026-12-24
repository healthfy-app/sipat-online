using System.Reflection;
using SipatOnline.ArchitectureTests.Scoreboard;

namespace SipatOnline.ArchitectureTests;

public sealed class ModuleDependencyTests
{
    private static readonly string[] Modules = ["Identity", "Tenancy", "Sipats", "Engagement", "Learning"];

    /// <summary>
    /// The inside of another module that one is allowed to know, and why. What a module needs of another goes in the other's
    /// contracts (P8): a new line here is a decision of its own, at the reviewer's sight.
    /// </summary>
    private static readonly string[] Crossings =
    [
        // the training's row is one for the two modules, kept by the shared Infrastructure (ADR 0002), and it holds the
        // status as the Sipats' aggregate names it: the queries of Learning ask it which trainings are out
        "Learning.Infrastructure → Sipats.Domain",
    ];

    /// <summary>
    /// What still does not fit the ADR 0001, and why. The line goes away with the reference: the test asks for both at once.
    /// </summary>
    private static readonly string[] Misfits =
    [
        // the row of a person's picture (UserPictureEntity) makes its address, which Identity publishes as a contract
        "Infrastructure → Identity.Contracts",
    ];

    /// <summary>
    /// The layers every module stands on, and what each may know of the platform (ADR 0001): the list is of what is allowed, so a
    /// project that is born tomorrow is refused until someone decides.
    /// </summary>
    [Fact]
    public void Each_layer_references_only_what_the_decision_allows()
    {
        string[] blocks = ["BuildingBlocks.Application", "BuildingBlocks.Domain"];
        string[] contracts = [.. Modules.Select(module => $"{module}.Contracts")];
        var allowed = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["BuildingBlocks.Domain"] = [],
            ["BuildingBlocks.Application"] = ["BuildingBlocks.Domain"],
            ["BuildingBlocks.Endpoints"] = blocks,
            ["Infrastructure"] = [.. blocks, .. Modules.Select(module => $"{module}.Domain")],
        };
        foreach (var module in Modules)
        {
            allowed[$"{module}.Domain"] = ["BuildingBlocks.Domain"];
            allowed[$"{module}.Application"] = [.. blocks, .. contracts, $"{module}.Domain"];
        }

        Assert.Equal(Misfits, allowed.SelectMany(layer => References($"SipatOnline.{layer.Key}")
            .Where(name => name.StartsWith("SipatOnline.", StringComparison.Ordinal)).Select(name => name["SipatOnline.".Length..])
            .Except(layer.Value).Select(to => $"{layer.Key} → {to}")).Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// The shared database side keeps the rows and serves every module: what one module promises to another is not its
    /// business, and a reference here would hand every contract to every module without anyone deciding it.
    /// </summary>
    [Fact]
    public void Infrastructure_knows_no_module_s_contracts() =>
        AssertDoesNotReference("SipatOnline.Infrastructure", Modules.Select(module => $"SipatOnline.{module}.Contracts").ToArray());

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

    /// <summary>
    /// A module meets another only through its contracts (P8). This sees the types each side uses, not a query: the modules
    /// share one database context, and a report may read through it what another module keeps (ADR 0001).
    /// </summary>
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
    public void Contracts_reference_only_the_shared_domain()
    {
        var contracts = RepositoryFiles.Source(".csproj")
            .Select(path => Path.GetFileNameWithoutExtension(path))
            .Where(name => name.EndsWith(".Contracts", StringComparison.Ordinal))
            .ToArray();

        Assert.NotEmpty(contracts);
        Assert.All(contracts, contract => Assert.All(
            References(contract).Where(name => name.StartsWith("SipatOnline.", StringComparison.Ordinal)),
            name => Assert.Equal("SipatOnline.BuildingBlocks.Domain", name)));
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
