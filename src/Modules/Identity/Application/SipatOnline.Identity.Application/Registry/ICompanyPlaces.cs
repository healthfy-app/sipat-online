using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>Whether a unit or a sector can be given to someone, a link or a request: it is one the company has in use.</summary>
public interface ICompanyPlaces
{
    /// <summary>Whether the unit is one of the company's in use.</summary>
    Task<bool> UnitListedAsync(TenantId tenantId, Guid unitId, CancellationToken cancellationToken);

    /// <summary>Whether the sector is one of the company's in use and, when <paramref name="units"/> come, of one of them.</summary>
    Task<bool> SectorOfferedAsync(
        TenantId tenantId,
        IReadOnlyCollection<Guid>? units,
        Guid sectorId,
        CancellationToken cancellationToken);
}
