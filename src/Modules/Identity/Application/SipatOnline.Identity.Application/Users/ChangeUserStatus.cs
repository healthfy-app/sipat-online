using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Users;

/// <summary>Takes someone's access away, or gives it back. The company never stays without an active administrator.</summary>
public sealed class ChangeUserStatus(ManagedUsers users, UserAccess reach, AccountAccess access, UserJournal journal)
    : IUseCase<ChangeUserStatusCommand, User>
{
    public async Task<Result<User>> HandleAsync(ChangeUserStatusCommand command, CancellationToken cancellationToken)
    {
        var userId = new UserId(command.UserId);
        var found = await users.FindAsync(userId, AccountPower.Account, cancellationToken);
        if (!found.IsSuccess) return Result<User>.Failure(found.Error);
        var (user, tenantId, _) = found.Value;

        await using var transaction = await journal.BeginAsync(cancellationToken);
        // only who reaches the whole company is told its numbers when there is no room
        var changed = command.IsActive
            ? await access.ReactivateAsync(tenantId, [userId.Value], (await reach.ReachAsync(cancellationToken)).WholeCompany, cancellationToken)
            : await access.DeactivateAsync(tenantId, [userId.Value], cancellationToken);
        if (!changed.IsSuccess) return Result<User>.Failure(changed.Error);
        if (command.IsActive)
            user.Reactivate();
        else
            user.Deactivate();
        return await users.RecordAsync(
            found.Value,
            command.IsActive ? UserAuditActions.Activated : UserAuditActions.Deactivated,
            transaction,
            cancellationToken);
    }
}
