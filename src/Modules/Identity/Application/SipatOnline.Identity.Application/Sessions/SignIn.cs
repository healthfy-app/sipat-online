using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Sessions;

/// <summary>
/// Opens a session in the company of the request. Each login has a few tries a minute at each address. A sign-in that
/// fails only says that it failed, except to someone whose signup still waits to be let in, or who is not an administrator
/// of a company whose last open day has passed: they are told so only with the right password, and no session stays open.
/// </summary>
public sealed class SignIn(UserAccess access, IUserSignInService sessions, ILoginThrottle throttle, IPendingSignups signups, ClosedCompanyLogin closed)
    : IUseCase<SignInCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(SignInCommand command, CancellationToken cancellationToken)
    {
        if (!await throttle.TryAcquireAsync(command.Host, command.LoginIdentifier, cancellationToken))
            return Result<bool>.Failure(IdentityErrors.TooManySignIns);
        if (await PasswordOpensAsync(command, cancellationToken))
        {
            if (await closed.RefusalAsync(access.Company().Value, command.LoginIdentifier!, cancellationToken) is not { } refusal)
                return Result<bool>.Success(true);
            await sessions.SignOutAsync(cancellationToken);
            return Result<bool>.Failure(refusal);
        }

        return Result<bool>.Failure(await signups.IsWaitingAsync(command.LoginIdentifier, command.Password, cancellationToken)
            ? IdentityErrors.SignupWaiting
            : IdentityErrors.SignInRefused);
    }

    private async Task<bool> PasswordOpensAsync(SignInCommand command, CancellationToken cancellationToken)
    {
        var company = access.Company();
        return company.IsSuccess && !string.IsNullOrWhiteSpace(command.LoginIdentifier) && !string.IsNullOrEmpty(command.Password) &&
            await sessions.SignInAsync(company.Value, command.LoginIdentifier, command.Password, cancellationToken);
    }
}
