namespace SipatOnline.Identity.Application.Registry;

/// <summary>Which sectors each unit has. A change is saved with <see cref="IRegistryStore.SaveAsync"/>.</summary>
public interface IUnitSectorStore
{
    Task<bool> UnitExistsAsync(Guid tenant, Guid unitId, CancellationToken cancellationToken);

    Task<ISet<Guid>> SectorsOfAsync(Guid unitId, CancellationToken cancellationToken);

    void Link(Guid tenant, Guid unitId, Guid sectorId);

    /// <summary>Takes a sector out of a unit on the next save; false when the unit does not have it.</summary>
    Task<bool> UnlinkAsync(Guid tenant, Guid unitId, Guid sectorId, CancellationToken cancellationToken);

    /// <summary>The people of the company who are in this unit and this sector.</summary>
    Task<int> PeopleInAsync(Guid tenant, Guid unitId, Guid sectorId, CancellationToken cancellationToken);
}
