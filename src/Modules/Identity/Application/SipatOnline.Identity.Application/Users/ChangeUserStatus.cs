using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Users;

/// <summary>Takes someone's access away, or gives it back. The company never stays without an active administrator.</summary>
public sealed class ChangeUserStatus(
    CompanyPeopleAccess people,
    IUserAccountStore store,
    AccountAccess access,
    AuditedChange audited,
    AuditLines lines) : IUseCase<ChangeUserStatusCommand, User>
{
    public async Task<Result<User>> HandleAsync(ChangeUserStatusCommand command, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return manager.Error;
        var found = await people.FindAsync(command.UserId, AccountPower.Account, cancellationToken);
        if (!found.IsSuccess) return found.Error;

        var (tenant, reach, _) = manager.Value;
        // only who reaches the whole company is told its numbers when there is no room
        var changed = await audited.RunAsync(
            token => command.IsActive
                ? access.ReactivateAsync(tenant, [command.UserId], reach.WholeCompany, token)
                : access.DeactivateAsync(tenant, [command.UserId], token),
            ids => ids.Select(id => lines.Account(tenant, command.IsActive ? UserAuditActions.Activated : UserAuditActions.Deactivated, id)).ToArray(),
            cancellationToken);
        if (!changed.IsSuccess) return changed.Error;

        return await store.FindAsync(tenant, new UserId(command.UserId), cancellationToken) is { } user
            ? Result<User>.Success(user)
            : IdentityErrors.CollaboratorNotFound;
    }
}
