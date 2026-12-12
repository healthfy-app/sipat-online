using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Sessions;

/// <summary>The session of whoever signs in: opened with a password, written again when their level changes, closed on the way out.</summary>
public interface IUserSignInService
{
    /// <summary>True when the password opens a session for the active account with this login in the company.</summary>
    Task<bool> SignInAsync(TenantId tenantId, string loginIdentifier, string password, CancellationToken cancellationToken);

    /// <summary>True when the password opens a session for the active operator of SIPAT Online with this login.</summary>
    Task<bool> SignInOperatorAsync(string loginIdentifier, string password, CancellationToken cancellationToken);

    /// <summary>Writes the session again with what the account is now. One whose stamp changed is ending, and stays as it is.</summary>
    Task RefreshAsync(CancellationToken cancellationToken);

    Task SignOutAsync(CancellationToken cancellationToken);
}
