namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>Whether a place a link is given is one of the company.</summary>
public interface ISignupPlaceChecks
{
    Task<bool> UnitIsActiveAsync(Guid tenant, Guid unitId, CancellationToken cancellationToken);

    Task<bool> SectorOfUnitAsync(Guid tenant, Guid unitId, Guid sectorId, CancellationToken cancellationToken);
}
