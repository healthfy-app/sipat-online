using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Users;

/// <summary>Takes someone's access away, or gives it back. The company never stays without an active administrator.</summary>
public sealed class ChangeUserStatus(ManagedUsers users, IUserAccountStore store, UserJournal journal)
    : IUseCase<ChangeUserStatusCommand, User>
{
    public async Task<Result<User>> HandleAsync(ChangeUserStatusCommand command, CancellationToken cancellationToken)
    {
        var userId = new UserId(command.UserId);
        var found = await users.FindAsync(userId, AccountPower.Account, cancellationToken);
        if (!found.IsSuccess) return Result<User>.Failure(found.Error);
        var (user, tenantId, level) = found.Value;

        await using var transaction = await journal.BeginAsync(cancellationToken);
        if (level == CompanyLevel.Administrator && !command.IsActive &&
            !await store.OthersAdministerAsync(tenantId, userId, cancellationToken))
            return Result<User>.Failure(IdentityErrors.LastAdministrator);
        if (command.IsActive)
            user.Reactivate();
        else
            user.Deactivate();
        return await users.SaveAsync(
            found.Value,
            command.IsActive ? UserAuditActions.Activated : UserAuditActions.Deactivated,
            transaction,
            cancellationToken);
    }
}
