using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Passwords;

/// <summary>What the recovery of a forgotten password reads and writes of an account.</summary>
public interface IPasswordRecoveryStore
{
    /// <summary>The company's active account with this login; null when there is none.</summary>
    Task<RecoveryAccount?> FindAsync(TenantId tenantId, string loginIdentifier, CancellationToken cancellationToken);

    /// <summary>
    /// Sets the new password with the key of the link. The key opens once, for a short time and only for the account it was
    /// made for; a password that does not meet the rules leaves the key good for another try.
    /// </summary>
    Task<Result<bool>> RedeemAsync(TenantId tenantId, Guid userId, string key, string newPassword, CancellationToken cancellationToken);
}
