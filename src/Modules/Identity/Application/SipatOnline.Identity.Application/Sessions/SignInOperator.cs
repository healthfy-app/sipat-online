using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Sessions;

/// <summary>Opens a session for an operator of SIPAT Online, with the same tries a minute as any other login.</summary>
public sealed class SignInOperator(IUserSignInService sessions, ILoginThrottle throttle) : IUseCase<SignInOperatorCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(SignInOperatorCommand command, CancellationToken cancellationToken)
    {
        if (!await throttle.TryAcquireAsync(command.Host, command.LoginIdentifier, cancellationToken))
            return IdentityErrors.TooManySignIns;
        var signedIn = !string.IsNullOrWhiteSpace(command.LoginIdentifier) && !string.IsNullOrEmpty(command.Password) &&
            await sessions.SignInOperatorAsync(command.LoginIdentifier, command.Password, cancellationToken);
        return signedIn ? Done.Success : IdentityErrors.SignInRefused;
    }
}
