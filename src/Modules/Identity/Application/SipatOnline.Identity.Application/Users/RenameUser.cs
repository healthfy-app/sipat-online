using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Users;

/// <summary>Corrects the name on someone's record.</summary>
public sealed class RenameUser(CompanyPeopleAccess people, IUserAccountStore store, AuditedChange audited, AuditLines lines)
    : IUseCase<RenameUserCommand, User>
{
    public async Task<Result<User>> HandleAsync(RenameUserCommand command, CancellationToken cancellationToken)
    {
        var found = await people.FindAsync(command.UserId, AccountPower.Record, cancellationToken);
        if (!found.IsSuccess) return found.Error;
        if (await store.FindAsync(found.Value.Tenant, new UserId(command.UserId), cancellationToken) is not { } user)
            return IdentityErrors.CollaboratorNotFound;
        var renamed = user.Rename(command.DisplayName);
        if (!renamed.IsSuccess) return renamed;

        return await audited.RunAsync(
            token => store.UpdateAsync(user, token),
            _ => lines.Account(user.TenantId, UserAuditActions.Renamed, command.UserId),
            cancellationToken);
    }
}
