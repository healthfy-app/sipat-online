using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Credentials;

/// <summary>What is corrected about someone's account beyond the name: the login and the password.</summary>
public interface ICredentialStore
{
    /// <summary>Saves the new login with whatever was written with it; a login another account of the company has refuses both.</summary>
    Task<Result<bool>> ChangeLoginAsync(TenantId tenantId, Guid userId, LoginIdentifier login, CancellationToken cancellationToken);

    /// <summary>Sets a new password; refused when it does not meet the security rules.</summary>
    Task<Result<bool>> ResetPasswordAsync(TenantId tenantId, Guid userId, string newPassword, CancellationToken cancellationToken);

    /// <summary>Ends the sessions opened with the old password and opens a locked-out account again, saving what was written meanwhile.</summary>
    Task EndSessionsAndUnlockAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken);
}
