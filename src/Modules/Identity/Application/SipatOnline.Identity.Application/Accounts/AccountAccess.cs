using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Accounts;

/// <summary>
/// Takes people's access away or gives it back, the same way for one person, for many and for the operation: the company
/// is held meanwhile, never stays without an active administrator, and whoever comes back takes a place again. Whoever
/// loses the access has their sessions ended and stops coordinating. It runs in the transaction of whoever asks, who
/// writes the history and commits.
/// </summary>
public sealed class AccountAccess(IAccountAccessStore store)
{
    /// <summary>Takes the access of these people of the company. Gives back whose access was really taken.</summary>
    public async Task<Result<IReadOnlyList<Guid>>> DeactivateAsync(
        TenantId tenantId,
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken)
    {
        await store.LockCompanyAsync(tenantId, cancellationToken);
        var leaving = await store.ChangingAsync(tenantId, userIds, isActive: false, cancellationToken);
        var ids = leaving.Select(holder => holder.Id).ToArray();
        if (leaving.Any(holder => holder.Administers) && !await store.OthersAdministerAsync(tenantId, ids, cancellationToken))
            return Result<IReadOnlyList<Guid>>.Failure(IdentityErrors.LastAdministrator);
        if (ids.Length == 0) return Result<IReadOnlyList<Guid>>.Success(ids);

        await store.SetActiveAsync(tenantId, ids, isActive: false, cancellationToken);
        // who loses the access stops coordinating; coming back, they come back as a collaborator
        await store.RevokeCoordinationAsync(tenantId, ids, cancellationToken);
        return Result<IReadOnlyList<Guid>>.Success(ids);
    }

    /// <summary>Gives the access back to these people of the company, when they fit. Gives back whose access was really given.</summary>
    /// <param name="told">Whether who asks may know the company's numbers in the refusal.</param>
    public async Task<Result<IReadOnlyList<Guid>>> ReactivateAsync(
        TenantId tenantId,
        IReadOnlyCollection<Guid> userIds,
        bool told,
        CancellationToken cancellationToken)
    {
        await store.LockCompanyAsync(tenantId, cancellationToken);
        var ids = (await store.ChangingAsync(tenantId, userIds, isActive: true, cancellationToken)).Select(holder => holder.Id).ToArray();
        if (ids.Length == 0) return Result<IReadOnlyList<Guid>>.Success(ids);
        // coming back takes a place again
        if (await store.NoRoomAsync(tenantId, ids.Length, told, cancellationToken) is { } full)
            return Result<IReadOnlyList<Guid>>.Failure(full);

        await store.SetActiveAsync(tenantId, ids, isActive: true, cancellationToken);
        return Result<IReadOnlyList<Guid>>.Success(ids);
    }
}
