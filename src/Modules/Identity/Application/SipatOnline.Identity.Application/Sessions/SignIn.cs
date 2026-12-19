using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Sessions;

/// <summary>
/// Opens a session in the company of the request. Each login has a few tries a minute at each address. A sign-in that
/// fails only says that it failed, except to someone whose signup still waits to be let in. A company whose last open day
/// has passed still lets its people in: the door of the closed company decides what each one reaches.
/// </summary>
public sealed class SignIn(UserAccess access, IUserSignInService sessions, ILoginThrottle throttle, IPendingSignups signups)
    : IUseCase<SignInCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(SignInCommand command, CancellationToken cancellationToken)
    {
        if (!await throttle.TryAcquireAsync(command.Host, command.LoginIdentifier, cancellationToken))
            return Result<bool>.Failure(IdentityErrors.TooManySignIns);
        if (await PasswordOpensAsync(command, cancellationToken)) return Result<bool>.Success(true);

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
