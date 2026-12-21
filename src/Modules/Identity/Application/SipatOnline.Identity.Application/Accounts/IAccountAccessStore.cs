using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Accounts;

/// <summary>
/// What taking someone's access away, or giving it back, reads and writes. It only reads and writes: the rules are
/// <see cref="AccountAccess"/>'s. What is written is saved with the transaction of whoever asks.
/// </summary>
public interface IAccountAccessStore
{
    /// <summary>One change of access at a time in the company: two at once could leave it without an administrator, or both take the last place.</summary>
    Task LockCompanyAsync(TenantId tenantId, CancellationToken cancellationToken);

    /// <summary>The people of the company, among these, whose access is not yet the one asked.</summary>
    Task<IReadOnlyList<AccessHolder>> ChangingAsync(
        TenantId tenantId,
        IReadOnlyCollection<Guid> userIds,
        bool isActive,
        CancellationToken cancellationToken);

    /// <summary>Whether someone active still administrates the company without these people.</summary>
    Task<bool> OthersAdministerAsync(TenantId tenantId, IReadOnlyCollection<Guid> leaving, CancellationToken cancellationToken);

    /// <summary>The refusal when <paramref name="adding"/> more people do not fit in the company's limit; null when they fit.</summary>
    /// <param name="told">Whether who is adding may know the numbers: they are the company's, not a unit's.</param>
    Task<DomainError?> NoRoomAsync(TenantId tenantId, int adding, bool told, CancellationToken cancellationToken);

    /// <summary>Writes the access of these people; whoever loses it gets a new stamp, which ends their open sessions.</summary>
    Task SetActiveAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, bool isActive, CancellationToken cancellationToken);

    /// <summary>Takes the units these people coordinate, with a line in the history for each.</summary>
    Task RevokeCoordinationAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken);
}
