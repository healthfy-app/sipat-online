using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Credentials;

/// <summary>
/// A new password for someone, when whoever asks takes care of their account. It is how the administrator gets a
/// locked-out collaborator back in on the day: the old sessions end and the account opens again. The password, the
/// sessions and the line in the history stay together, or none does.
/// </summary>
public sealed class ResetEmployeePassword(CompanyPeopleAccess people, ICredentialStore credentials, AuditedChange audited, AuditLines lines)
    : IUseCase<ResetEmployeePasswordCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(ResetEmployeePasswordCommand command, CancellationToken cancellationToken)
    {
        var found = await people.FindAsync(command.UserId, AccountPower.Account, cancellationToken);
        if (!found.IsSuccess) return found.Error;
        if (string.IsNullOrEmpty(command.NewPassword)) return IdentityErrors.PasswordRequired;

        var tenant = found.Value.Tenant;
        return await audited.RunAsync(
            token => credentials.ResetPasswordAsync(tenant, command.UserId, command.NewPassword, token)
                .Then(_ => credentials.EndSessionsAndUnlockAsync(tenant, command.UserId, token)),
            _ => lines.Account(tenant, UserAuditActions.PasswordReset, command.UserId),
            cancellationToken);
    }
}
