using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>A request put right before it is decided.</summary>
public interface ISignupCorrectionStore
{
    Task<SignupDeskRequest?> FindPendingAsync(TenantId tenant, PeopleScope scope, Guid requestId, CancellationToken cancellationToken);

    Task<bool> UnitIsActiveAsync(TenantId tenant, Guid unitId, CancellationToken cancellationToken);

    /// <summary>An active sector of the company; for a coordinator, also one of the unit.</summary>
    Task<bool> SectorAllowedAsync(TenantId tenant, Guid? unitId, Guid sectorId, bool wholeCompany, CancellationToken cancellationToken);

    /// <summary>Whether a collaborator has this login or registration, or someone else waits with this login.</summary>
    Task<bool> RegistrationTakenAsync(TenantId tenant, Guid exceptRequestId, string normalizedLogin, string registration, CancellationToken cancellationToken);

    /// <summary>Saves what was put right in a request found; false when its login was taken at the same moment, and then nothing stays.</summary>
    Task<bool> SaveAsync(SignupDeskRequest request, CancellationToken cancellationToken);
}
