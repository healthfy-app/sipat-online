using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Accounts;

/// <summary>What changes the account itself: the administrator's profile. Its access is <see cref="IAccountAccessStore"/>'s.</summary>
public interface ICompanyAccountStore
{
    /// <summary>Whether this person administrates the company.</summary>
    Task<bool> IsAdministratorAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken);

    /// <summary>Gives the account the administrator's profile, saving what was written meanwhile.</summary>
    Task<Result<Done>> GiveAdministrationAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Back to collaborator: the administrator's profile goes, the participant's stays, and the sessions that still
    /// carry the old profile end. Saves what was written meanwhile.
    /// </summary>
    Task<Result<Done>> TakeAdministrationAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken);
}
