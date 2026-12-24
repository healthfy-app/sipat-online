using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>Whether a place a link is given is one of the company.</summary>
public interface ISignupPlaceChecks
{
    Task<bool> UnitIsActiveAsync(TenantId tenant, Guid unitId, CancellationToken cancellationToken);

    Task<bool> SectorOfUnitAsync(TenantId tenant, Guid unitId, Guid sectorId, CancellationToken cancellationToken);
}
