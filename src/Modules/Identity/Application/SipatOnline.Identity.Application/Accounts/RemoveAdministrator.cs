using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Accounts;

/// <summary>An administrator goes back to being a collaborator. Only the operation decides it, and never with the last one.</summary>
public sealed class RemoveAdministrator(
    CompanyPeopleAccess people,
    ICompanyPeopleStore peopleStore,
    ICompanyAccountStore accounts,
    UserJournal journal) : IUseCase<RemoveAdministratorCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RemoveAdministratorCommand command, CancellationToken cancellationToken)
    {
        var appointer = await people.AppointerAsync(cancellationToken);
        if (!appointer.IsSuccess) return appointer.Error;
        var tenant = appointer.Value.Tenant;

        await using var transaction = await journal.BeginAsync(cancellationToken);
        await peopleStore.LockCompanyAsync(tenant, cancellationToken);
        if (!await accounts.IsAdministratorAsync(tenant, command.UserId, cancellationToken))
            return IdentityErrors.AdministratorNotFound;
        if (!await peopleStore.OthersAdministerAsync(tenant, [command.UserId], cancellationToken))
            return IdentityErrors.LastAdministrator;

        await journal.WriteAsync(UserAuditActions.AdministratorRemoved, command.UserId, cancellationToken);
        var taken = await accounts.TakeAdministrationAsync(tenant, command.UserId, cancellationToken);
        if (!taken.IsSuccess) return taken;
        await transaction.CommitAsync(cancellationToken);
        return Done.Success;
    }
}
