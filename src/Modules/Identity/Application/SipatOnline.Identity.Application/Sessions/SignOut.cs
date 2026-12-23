using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Sessions;

/// <summary>Ends the session of whoever asks.</summary>
public sealed class SignOut(IUserSignInService sessions) : IUseCase<SignOutCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(SignOutCommand command, CancellationToken cancellationToken)
    {
        await sessions.SignOutAsync(cancellationToken);
        return Done.Success;
    }
}
