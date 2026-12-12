using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Credentials;

/// <summary>
/// A new password for someone, when whoever asks takes care of their account. It is how the administrator gets a
/// locked-out collaborator back in on the day: the old sessions end and the account opens again.
/// </summary>
public sealed class ResetEmployeePassword(CompanyPeopleAccess people, ICredentialStore credentials, UserJournal journal)
    : IUseCase<ResetEmployeePasswordCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(ResetEmployeePasswordCommand command, CancellationToken cancellationToken)
    {
        var found = await people.FindAsync(command.UserId, AccountPower.Account, cancellationToken);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        if (string.IsNullOrEmpty(command.NewPassword)) return Result<bool>.Failure(IdentityErrors.PasswordRequired);
        var tenant = found.Value.Tenant;
        var reset = await credentials.ResetPasswordAsync(tenant, command.UserId, command.NewPassword, cancellationToken);
        if (!reset.IsSuccess) return reset;

        // saved with the next update of the account
        await journal.WriteAsync(UserAuditActions.PasswordReset, command.UserId, cancellationToken);
        await credentials.EndSessionsAndUnlockAsync(tenant, command.UserId, cancellationToken);
        return Result<bool>.Success(true);
    }
}
