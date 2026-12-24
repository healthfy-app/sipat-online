using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>What a request put right before it is decided is checked against, and where it is saved.</summary>
public interface ISignupCorrectionStore
{
    /// <summary>Whether a collaborator has this login or registration, or someone else waits with this login.</summary>
    Task<bool> RegistrationTakenAsync(TenantId tenant, Guid exceptRequestId, string normalizedLogin, string registration, CancellationToken cancellationToken);

    /// <summary>Saves what was put right in a request held by whoever asks; false when its login was taken at the same moment.</summary>
    Task<bool> SaveAsync(TenantId tenant, SignupDeskRequest request, CancellationToken cancellationToken);
}
