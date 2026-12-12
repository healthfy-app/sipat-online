using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>A request put right before it is decided.</summary>
public interface ISignupCorrectionStore
{
    Task<SignupDeskRequest?> FindPendingAsync(Guid tenant, PeopleScope scope, Guid requestId, CancellationToken cancellationToken);

    Task<bool> UnitIsActiveAsync(Guid tenant, Guid unitId, CancellationToken cancellationToken);

    /// <summary>An active sector of the company; for a coordinator, also one of the unit.</summary>
    Task<bool> SectorAllowedAsync(Guid tenant, Guid? unitId, Guid sectorId, bool wholeCompany, CancellationToken cancellationToken);

    /// <summary>Whether a collaborator has this login or registration, or someone else waits with this login.</summary>
    Task<bool> RegistrationTakenAsync(Guid tenant, Guid exceptRequestId, string normalizedLogin, string registration, CancellationToken cancellationToken);

    /// <summary>Saves what was put right in a request found; false when its login was taken at the same moment, and then nothing stays.</summary>
    Task<bool> SaveAsync(SignupDeskRequest request, CancellationToken cancellationToken);
}
