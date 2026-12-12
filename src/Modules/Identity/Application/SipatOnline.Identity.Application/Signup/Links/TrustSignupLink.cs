using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>Someone of the company looked at the wrong guesses and it is their own people: the list lets in by itself again.</summary>
public sealed class TrustSignupLink(SignupLinkAccess access, SignupLinkSaver saver) : IUseCase<TrustSignupLinkCommand, SignupLinkView>
{
    public async Task<Result<SignupLinkView>> HandleAsync(TrustSignupLinkCommand command, CancellationToken cancellationToken)
    {
        var found = await access.FindAsync(command.Id, cancellationToken);
        return found.IsSuccess
            ? await saver.SaveAsync(found.Value with { Misses = 0 }, "signup.link.trusted", cancellationToken)
            : Result<SignupLinkView>.Failure(found.Error);
    }
}
