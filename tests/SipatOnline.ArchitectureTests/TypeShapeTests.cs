using SipatOnline.ArchitectureTests.Scoreboard;

namespace SipatOnline.ArchitectureTests;

/// <summary>
/// Small ports and small classes: an interface keeps to eight methods and a class to six constructor dependencies. The
/// ones above today are listed in the scoreboard and may only shrink.
/// </summary>
public sealed class TypeShapeTests
{
    [Fact]
    public void Interfaces_do_not_grow_past_eight_methods() =>
        ScoreboardFile.Load().Enforce("interface-methods", TypeShape.InterfaceMethods(), TypeShape.MaxInterfaceMethods);

    [Fact]
    public void Classes_do_not_take_more_than_six_dependencies() =>
        ScoreboardFile.Load().Enforce("constructor-dependencies", TypeShape.ConstructorDependencies(), TypeShape.MaxConstructorDependencies);

    /// <summary>What a domain object keeps changes only by its own methods, where its rules are.</summary>
    [Fact]
    public void Nobody_outside_changes_what_a_domain_object_keeps() =>
        Assert.Empty(TypeShape.OpenProperties(TypeShape.ProductTypes().Where(type => type.Assembly.GetName().Name!.EndsWith(".Domain", StringComparison.Ordinal))));

    [Fact]
    public void Tells_what_anybody_may_change_from_what_is_said_once() =>
        Assert.Equal([$"{typeof(Draft).FullName}.{nameof(Draft.Open)}"], TypeShape.OpenProperties([typeof(Draft), typeof(Data)]));

    [Fact]
    public void Counts_services_and_not_records_of_data()
    {
        Assert.Equal(3, TypeShape.DependenciesOf(typeof(Service)));
        Assert.Equal(0, TypeShape.DependenciesOf(typeof(Data)));
        Assert.Equal(0, TypeShape.DependenciesOf(typeof(Listing)));
    }

    [Fact]
    public void Reads_every_product_assembly()
    {
        var names = TypeShape.ProductTypes().Select(type => type.Assembly.GetName().Name ?? "").Distinct().ToList();

        Assert.Contains("SipatOnline.Api", names);
        Assert.Contains("SipatOnline.Infrastructure", names);
        Assert.Contains("SipatOnline.DevelopmentData", names);
        Assert.Contains("SipatOnline.Learning.Application", names);
        Assert.Contains("SipatOnline.BuildingBlocks.Endpoints", names);
        Assert.Contains("SipatOnline.Tenancy.Infrastructure", names);
        Assert.Contains("SipatOnline.Tenancy.Endpoints", names);
        Assert.Contains("SipatOnline.Sipats.Infrastructure", names);
        Assert.Contains("SipatOnline.Sipats.Endpoints", names);
        Assert.Contains("SipatOnline.Identity.Infrastructure", names);
        Assert.Contains("SipatOnline.Identity.Endpoints", names);
        Assert.DoesNotContain(names, name => name.EndsWith("Tests", StringComparison.Ordinal));
    }

    private sealed class Service(IDisposable injected, ICloneable another, int limit)
    {
        public object[] Taken { get; } = [injected, another, limit];
    }

    private sealed record Data(IDisposable Source, string Name);

    private sealed class Draft
    {
        public string? Open { get; set; }

        public string? Said { get; init; }

        public string? Ruled { get; private set; } = string.Empty;
    }

    private sealed class Listing(IReadOnlyList<string> lines)
    {
        public int Count { get; } = lines.Count;
    }
}
