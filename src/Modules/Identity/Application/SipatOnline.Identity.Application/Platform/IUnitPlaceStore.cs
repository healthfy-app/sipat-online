namespace SipatOnline.Identity.Application.Platform;

/// <summary>Where the units of every company are.</summary>
public interface IUnitPlaceStore
{
    Task<IReadOnlyList<UnitPlace>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Saves the city, and the history waiting with it. False when the company has no such unit.</summary>
    Task<bool> ChangeCityAsync(Guid companyId, Guid unitId, UnitCity city, CancellationToken cancellationToken);
}
