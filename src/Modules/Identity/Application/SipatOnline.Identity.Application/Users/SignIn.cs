using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Users;

/// <summary>Opens a session in the company of the request. A sign-in that fails only says that it failed.</summary>
public sealed class SignIn(UserAccess access, IUserSignInService sessions) : IUseCase<SignInCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(SignInCommand command, CancellationToken cancellationToken)
    {
        var company = access.Company();
        if (!company.IsSuccess || string.IsNullOrWhiteSpace(command.LoginIdentifier) || string.IsNullOrEmpty(command.Password))
            return Result<bool>.Success(false);
        return await sessions.SignInAsync(company.Value, command.LoginIdentifier, command.Password, cancellationToken);
    }
}
