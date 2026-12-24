using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.Credentials;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Passwords;

/// <summary>
/// The new password of who came by the link of the e-mail. The key of the link is the proof that the e-mail is theirs; it
/// opens once. The sessions opened with the old password end, and an account locked by wrong tries opens again. All of it
/// stays, or none does: a link whose password was not kept still opens.
/// </summary>
public sealed class ChooseNewPassword(
    UserAccess access,
    IPasswordRecoveryStore accounts,
    ICredentialStore credentials,
    AuditedChange audited,
    AuditLines lines) : IUseCase<ChooseNewPasswordCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(ChooseNewPasswordCommand command, CancellationToken cancellationToken)
    {
        var company = access.Company();
        if (!company.IsSuccess || string.IsNullOrWhiteSpace(command.Key)) return IdentityErrors.RecoveryLinkSpent;
        if (string.IsNullOrEmpty(command.NewPassword)) return IdentityErrors.PasswordRequired;

        var tenant = company.Value;
        return await audited.RunAsync(
            token => accounts.RedeemAsync(tenant, command.UserId, command.Key, command.NewPassword, token)
                .Then(_ => credentials.EndSessionsAndUnlockAsync(tenant, command.UserId, token)),
            _ => lines.Account(tenant, UserAuditActions.PasswordRecovered, command.UserId),
            cancellationToken);
    }
}
