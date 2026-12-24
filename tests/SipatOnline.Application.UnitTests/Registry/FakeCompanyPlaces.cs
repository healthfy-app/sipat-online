using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Registry;

namespace SipatOnline.Application.UnitTests.Registry;

/// <summary>The units and the sectors a company has in use, the sectors of each unit, and where a sector was asked for.</summary>
internal sealed class FakeCompanyPlaces : ICompanyPlaces
{
    public HashSet<Guid> Units { get; } = [];
    public HashSet<Guid> Sectors { get; } = [];
    public HashSet<(Guid Unit, Guid Sector)> SectorsOfUnits { get; } = [];
    public List<IReadOnlyCollection<Guid>?> SectorAsks { get; } = [];

    public Task<bool> UnitListedAsync(TenantId tenantId, Guid unitId, CancellationToken cancellationToken) => Task.FromResult(Units.Contains(unitId));

    public Task<bool> SectorOfferedAsync(TenantId tenantId, IReadOnlyCollection<Guid>? units, Guid sectorId, CancellationToken cancellationToken)
    {
        SectorAsks.Add(units);
        return Task.FromResult(Sectors.Contains(sectorId) && (units is null || units.Any(unit => SectorsOfUnits.Contains((unit, sectorId)))));
    }
}
