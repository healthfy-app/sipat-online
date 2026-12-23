using FluentValidation;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>
/// The operation makes an account in a company, from its own address: a collaborator or an administrator. The account and
/// its lines in the history are one transaction.
/// </summary>
public sealed class ProvisionPlatformUser(
    PlatformOperatorCheck operation,
    IValidator<ProvisionUserRequest> validator,
    IPlatformCompanyQueries companies,
    IUserAccountStore accounts,
    UserJournal journal,
    TimeProvider clock) : IUseCase<ProvisionPlatformUserCommand, PlatformUserSummary>
{
    public async Task<Result<PlatformUserSummary>> HandleAsync(ProvisionPlatformUserCommand command, CancellationToken cancellationToken)
    {
        if (!operation.Allowed) return PlatformUserErrors.Forbidden;
        var account = command.Account;
        var validation = await validator.ValidateAsync(account, cancellationToken);
        if (!validation.IsValid) return IdentityErrors.Invalid(validation);
        if (!Guid.TryParse(operation.ActorId, out var actorId)) return PlatformUserErrors.ActorRequired;
        if (await companies.FindAsync(command.CompanyId, cancellationToken) is not { } company) return PlatformUserErrors.CompanyNotFound;
        if (!company.IsActive) return PlatformUserErrors.CompanyInactive;
        var user = User.Create(new TenantId(company.Id), account.LoginIdentifier, account.DisplayName, clock.GetUtcNow());
        if (!user.IsSuccess) return user.Error;

        return (await CreateAsync(user.Value, account, actorId.ToString("D"), cancellationToken)).Map(created => new PlatformUserSummary(
            created.Id.Value,
            company.Id,
            company.Key,
            company.Name,
            created.LoginIdentifier.Value,
            created.DisplayName.Value,
            [account.Role],
            created.IsActive,
            created.CreatedAt));
    }

    private async Task<Result<User>> CreateAsync(User user, ProvisionUserRequest account, string actorId, CancellationToken cancellationToken)
    {
        await using var transaction = await journal.BeginAsync(cancellationToken);
        var created = await accounts.CreateAsync(user, account.InitialPassword, account.Role, cancellationToken);
        if (!created.IsSuccess) return created;
        var userId = created.Value.Id.Value;
        await journal.WriteAsync(actorId, user.TenantId, UserAuditActions.ProvisionedByOperation, userId, cancellationToken);
        if (account.Role == PlatformRoles.ClientAdmin)
            await journal.WriteAsync(actorId, user.TenantId, UserAuditActions.LevelGiven, userId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return created;
    }
}
