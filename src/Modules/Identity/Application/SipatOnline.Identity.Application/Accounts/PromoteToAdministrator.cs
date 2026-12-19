using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Accounts;

/// <summary>
/// A collaborator starts administrating the company, with the same account, password and progress; only what it may do
/// changes. Only the operation decides it. Whoever coordinated stops: they reach everything now.
/// </summary>
public sealed class PromoteToAdministrator(
    CompanyPeopleAccess people,
    ICompanyPeopleStore peopleStore,
    ICompanyAccountStore accounts,
    UserJournal journal) : IUseCase<PromoteToAdministratorCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(PromoteToAdministratorCommand command, CancellationToken cancellationToken)
    {
        var appointer = await people.AppointerAsync(cancellationToken, adds: true);
        if (!appointer.IsSuccess) return Result<bool>.Failure(appointer.Error);
        var tenant = appointer.Value.Tenant;

        await using var transaction = await journal.BeginAsync(cancellationToken);
        await peopleStore.LockCompanyAsync(tenant, cancellationToken);
        var found = await people.FindAsync(command.UserId, AccountPower.Account, cancellationToken);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        if (!found.Value.IsActive) return Result<bool>.Failure(IdentityErrors.Inactive);
        if (await accounts.IsAdministratorAsync(tenant, command.UserId, cancellationToken))
            return Result<bool>.Failure(IdentityErrors.AlreadyAdministrator);

        // the audit goes in the same save as the change
        await accounts.RevokeCoordinationAsync(tenant, [command.UserId], cancellationToken);
        await journal.WriteAsync(UserAuditActions.LevelGiven, command.UserId, cancellationToken);
        var given = await accounts.GiveAdministrationAsync(tenant, command.UserId, cancellationToken);
        if (!given.IsSuccess) return given;
        await transaction.CommitAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
