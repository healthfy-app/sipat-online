using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>Where the units of every company are.</summary>
public interface IUnitPlaceStore
{
    Task<IReadOnlyList<UnitPlace>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Saves the city. False when the company has no such unit.</summary>
    Task<bool> ChangeCityAsync(TenantId company, Guid unitId, UnitCity city, CancellationToken cancellationToken);
}
