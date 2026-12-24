using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Team;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Accounts;

/// <summary>
/// Takes people's access away or gives it back, the same way for one person, for many and for the operation: the company
/// is held meanwhile, never stays without an active administrator, and whoever comes back takes a place again and finds
/// the trainings already live. Whoever loses the access has their sessions ended and stops coordinating. It runs in the
/// transaction of whoever asks, who writes the history and commits.
/// </summary>
public sealed class AccountAccess(
    IAccountAccessStore store,
    IAdministrationGuard guard,
    ICoordinationStore coordination,
    IParticipantArrival arrival)
{
    /// <summary>Takes the access of these people of the company.</summary>
    public async Task<Result<AccessChange>> DeactivateAsync(
        TenantId tenantId,
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken)
    {
        await guard.LockCompanyAsync(tenantId, cancellationToken);
        var leaving = await store.ChangingAsync(tenantId, userIds, isActive: false, cancellationToken);
        var ids = leaving.Select(holder => holder.Id).ToArray();
        if (leaving.Any(holder => holder.Administers) && !await guard.OthersAdministerAsync(tenantId, ids, cancellationToken))
            return IdentityErrors.LastAdministrator;
        if (ids.Length == 0) return Result<AccessChange>.Success(AccessChange.None);

        await store.SetActiveAsync(tenantId, ids, isActive: false, cancellationToken);
        // who loses the access stops coordinating; coming back, they come back as a collaborator
        return Result<AccessChange>.Success(new AccessChange(ids, await coordination.TakeAllAsync(tenantId, ids, cancellationToken)));
    }

    /// <summary>Gives the access back to these people of the company, when they fit.</summary>
    /// <param name="told">Whether who asks may know the company's numbers in the refusal.</param>
    public async Task<Result<AccessChange>> ReactivateAsync(
        TenantId tenantId,
        IReadOnlyCollection<Guid> userIds,
        bool told,
        CancellationToken cancellationToken)
    {
        await guard.LockCompanyAsync(tenantId, cancellationToken);
        var ids = (await store.ChangingAsync(tenantId, userIds, isActive: true, cancellationToken)).Select(holder => holder.Id).ToArray();
        if (ids.Length == 0) return Result<AccessChange>.Success(AccessChange.None);
        // coming back takes a place again
        if (await store.NoRoomAsync(tenantId, ids.Length, told, cancellationToken) is { } full) return full;

        await store.SetActiveAsync(tenantId, ids, isActive: true, cancellationToken);
        // what went live while they were out reaches them now, not on their next visit
        await arrival.ArrivedAsync(tenantId, ids.Select(id => new UserId(id)).ToArray(), cancellationToken);
        return Result<AccessChange>.Success(new AccessChange(ids, []));
    }
}
