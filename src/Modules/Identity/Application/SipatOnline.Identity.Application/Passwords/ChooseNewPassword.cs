using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Credentials;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Passwords;

/// <summary>
/// The new password of who came by the link of the e-mail. The key of the link is the proof that the e-mail is theirs; it
/// opens once. The sessions opened with the old password end, and an account locked by wrong tries opens again.
/// </summary>
public sealed class ChooseNewPassword(UserAccess access, IPasswordRecoveryStore accounts, ICredentialStore credentials, UserJournal journal)
    : IUseCase<ChooseNewPasswordCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(ChooseNewPasswordCommand command, CancellationToken cancellationToken)
    {
        var company = access.Company();
        if (!company.IsSuccess || string.IsNullOrWhiteSpace(command.Key)) return Result<bool>.Failure(IdentityErrors.RecoveryLinkSpent);
        if (string.IsNullOrEmpty(command.NewPassword)) return Result<bool>.Failure(IdentityErrors.PasswordRequired);

        var redeemed = await accounts.RedeemAsync(company.Value, command.UserId, command.Key, command.NewPassword, cancellationToken);
        if (!redeemed.IsSuccess) return redeemed;

        // saved with the next update of the account
        await journal.WriteAsync(UserAuditActions.PasswordRecovered, command.UserId, cancellationToken);
        await credentials.EndSessionsAndUnlockAsync(company.Value, command.UserId, cancellationToken);
        return Result<bool>.Success(true);
    }
}
