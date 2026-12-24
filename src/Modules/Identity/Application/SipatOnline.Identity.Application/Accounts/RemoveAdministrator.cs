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
    AuditedChange audited,
    AuditLines lines) : IUseCase<RemoveAdministratorCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RemoveAdministratorCommand command, CancellationToken cancellationToken)
    {
        var appointer = await people.AppointerAsync(cancellationToken);
        if (!appointer.IsSuccess) return appointer.Error;
        var tenant = appointer.Value.Tenant;

        return await audited.RunAsync(
            token => RemoveAsync(tenant, command.UserId, token),
            _ => lines.Account(tenant, UserAuditActions.AdministratorRemoved, command.UserId),
            cancellationToken);
    }

    private async Task<Result<Done>> RemoveAsync(TenantId tenant, Guid userId, CancellationToken cancellationToken)
    {
        await peopleStore.LockCompanyAsync(tenant, cancellationToken);
        if (!await accounts.IsAdministratorAsync(tenant, userId, cancellationToken)) return IdentityErrors.AdministratorNotFound;
        if (!await peopleStore.OthersAdministerAsync(tenant, [userId], cancellationToken)) return IdentityErrors.LastAdministrator;
        return await accounts.TakeAdministrationAsync(tenant, userId, cancellationToken);
    }
}
