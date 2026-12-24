using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>The operation makes an account in a company, from its own address: a collaborator or an administrator.</summary>
public sealed class ProvisionPlatformUser(PlatformOperatorCheck operation, IPlatformCompanyQueries companies, AccountProvisioning accounts)
    : IUseCase<ProvisionPlatformUserCommand, PlatformUserSummary>
{
    public async Task<Result<PlatformUserSummary>> HandleAsync(ProvisionPlatformUserCommand command, CancellationToken cancellationToken)
    {
        if (!operation.Allowed) return PlatformUserErrors.Forbidden;
        var account = command.Account;
        if (account.Refusal() is { } lacking) return lacking;
        if (!Guid.TryParse(operation.ActorId, out _)) return PlatformDirectoryErrors.ActorRequired;
        if (await companies.FindAsync(new TenantId(command.CompanyId), cancellationToken) is not { } company) return PlatformUserErrors.CompanyNotFound;
        if (!company.IsActive) return PlatformUserErrors.CompanyInactive;

        var made = await accounts.ProvisionAsync(company.Id, account, UserAuditActions.ProvisionedByOperation, cancellationToken);
        return made.Map(user => new PlatformUserSummary(
            user.Id.Value,
            company.Id.Value,
            company.Key,
            company.Name,
            user.LoginIdentifier.Value,
            user.DisplayName.Value,
            [account.Role],
            user.IsActive,
            user.CreatedAt));
    }
}
