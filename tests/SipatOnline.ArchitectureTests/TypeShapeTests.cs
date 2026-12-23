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

    private sealed class Listing(IReadOnlyList<string> lines)
    {
        public int Count { get; } = lines.Count;
    }
}
