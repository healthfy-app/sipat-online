using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>Which sectors each unit has.</summary>
public interface IUnitSectorStore
{
    Task<bool> UnitExistsAsync(TenantId tenant, Guid unitId, CancellationToken cancellationToken);

    Task<ISet<Guid>> SectorsOfAsync(TenantId tenant, Guid unitId, CancellationToken cancellationToken);

    /// <summary>Puts these sectors in the unit; one it already has stays.</summary>
    Task LinkAsync(TenantId tenant, Guid unitId, IReadOnlyCollection<Guid> sectorIds, CancellationToken cancellationToken);

    Task UnlinkAsync(TenantId tenant, Guid unitId, Guid sectorId, CancellationToken cancellationToken);

    /// <summary>The people of the company who are in this unit and this sector.</summary>
    Task<int> PeopleInAsync(TenantId tenant, Guid unitId, Guid sectorId, CancellationToken cancellationToken);
}
