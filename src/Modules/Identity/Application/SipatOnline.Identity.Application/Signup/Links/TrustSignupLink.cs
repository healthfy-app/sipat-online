using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>Someone of the company looked at the wrong guesses and it is their own people: the list lets in by itself again.</summary>
public sealed class TrustSignupLink(SignupLinkAccess access, SignupLinkSaver saver) : IUseCase<TrustSignupLinkCommand, SignupLinkView>
{
    public async Task<Result<SignupLinkView>> HandleAsync(TrustSignupLinkCommand command, CancellationToken cancellationToken)
    {
        var found = await access.FindAsync(command.Id, cancellationToken);
        if (!found.IsSuccess) return found.Error;
        return await saver.UpdateAsync(found.Value with { Misses = 0 }, SignupAuditActions.LinkTrusted, cancellationToken);
    }
}
