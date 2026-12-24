using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Team;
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
    ICoordinationStore coordination,
    AuditedChange audited,
    AuditLines lines) : IUseCase<PromoteToAdministratorCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(PromoteToAdministratorCommand command, CancellationToken cancellationToken)
    {
        var appointer = await people.AppointerAsync(cancellationToken, adds: true);
        if (!appointer.IsSuccess) return appointer.Error;
        var tenant = appointer.Value.Tenant;

        return (await audited.RunAsync(
            token => PromoteAsync(tenant, command.UserId, token),
            taken => [lines.Account(tenant, UserAuditActions.LevelGiven, command.UserId), .. lines.Coordination(tenant, [], taken)],
            cancellationToken)).AsDone();
    }

    /// <summary>The profile given, and the units taken with it.</summary>
    private async Task<Result<IReadOnlyCollection<CoordinationLink>>> PromoteAsync(TenantId tenant, Guid userId, CancellationToken cancellationToken)
    {
        await peopleStore.LockCompanyAsync(tenant, cancellationToken);
        var found = await people.FindAsync(userId, AccountPower.Account, cancellationToken);
        if (!found.IsSuccess) return found.Error;
        if (!found.Value.IsActive) return IdentityErrors.Inactive;
        if (await accounts.IsAdministratorAsync(tenant, userId, cancellationToken)) return IdentityErrors.AlreadyAdministrator;

        var taken = await coordination.TakeAllAsync(tenant, [userId], cancellationToken);
        return (await accounts.GiveAdministrationAsync(tenant, userId, cancellationToken)).Map(_ => taken);
    }
}
