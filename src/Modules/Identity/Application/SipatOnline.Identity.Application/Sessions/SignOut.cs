using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Sessions;

/// <summary>Ends the session of whoever asks.</summary>
public sealed class SignOut(IUserSignInService sessions) : IUseCase<SignOutCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(SignOutCommand command, CancellationToken cancellationToken)
    {
        await sessions.SignOutAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
