using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Accounts;

/// <summary>What changes the account itself: the administrator's profile, and whether it still has the access.</summary>
public interface ICompanyAccountStore
{
    /// <summary>Whether this person administrates the company.</summary>
    Task<bool> IsAdministratorAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken);

    /// <summary>Takes the units these people coordinate. It is saved with the change that made them lose it.</summary>
    Task RevokeCoordinationAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken);

    /// <summary>Gives the account the administrator's profile, saving what was written meanwhile.</summary>
    Task<Result<bool>> GiveAdministrationAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Back to collaborator: the administrator's profile goes, the participant's stays, and the sessions that still
    /// carry the old profile end. Saves what was written meanwhile.
    /// </summary>
    Task<Result<bool>> TakeAdministrationAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Takes the access of these people's active accounts, ending their sessions, and the units they coordinate. It is
    /// saved with the transaction. Gives back whose access was taken.
    /// </summary>
    Task<IReadOnlyList<Guid>> DeactivateAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken);
}
