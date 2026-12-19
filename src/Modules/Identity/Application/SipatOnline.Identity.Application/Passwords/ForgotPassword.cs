using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Passwords;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Passwords;

/// <summary>
/// The way back in for who forgot the password, in the company of the request. An account with an e-mail gets the link
/// there; one without it is told to who takes care of it. The answer is the same whether the login exists or not, so
/// nobody learns logins here, and each login has only a few asks a minute at each address.
/// </summary>
public sealed class ForgotPassword(UserAccess access, ILoginThrottle throttle, IPasswordRecoveryStore accounts, IPasswordLinkMail mail, IPasswordHelp help)
    : IUseCase<ForgotPasswordCommand, bool>
{
    /// <summary>Counted apart from the tries of the login itself: asking for the link does not spend them.</summary>
    private const string Budget = "senha:";

    public async Task<Result<bool>> HandleAsync(ForgotPasswordCommand command, CancellationToken cancellationToken)
    {
        var login = command.LoginIdentifier?.Trim();
        if (!await throttle.TryAcquireAsync(command.Host, Budget + login, cancellationToken))
            return Result<bool>.Failure(IdentityErrors.TooManySignIns);

        var company = access.Company();
        if (!company.IsSuccess || string.IsNullOrEmpty(login)) return Result<bool>.Success(true);
        if (await accounts.FindAsync(company.Value, login, cancellationToken) is not { } account) return Result<bool>.Success(true);

        if (account.HasEmail) await mail.AskAsync(account.Id, cancellationToken);
        else await help.AskAsync(company.Value.Value, account.Id, account.Administrator, cancellationToken);
        return Result<bool>.Success(true);
    }
}
