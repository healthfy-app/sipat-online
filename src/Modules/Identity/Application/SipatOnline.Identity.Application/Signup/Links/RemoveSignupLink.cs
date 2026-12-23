using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>Takes a link away. Who signed up by it stays.</summary>
public sealed class RemoveSignupLink(SignupLinkAccess access, ISignupLinkStore links, SignupLinkHistory history) : IUseCase<RemoveSignupLinkCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RemoveSignupLinkCommand command, CancellationToken cancellationToken)
    {
        var found = await access.FindAsync(command.Id, cancellationToken);
        if (!found.IsSuccess) return found.Error;
        await history.WriteAsync(found.Value.Id, "signup.link.removed", cancellationToken);
        await links.RemoveAsync(found.Value, cancellationToken);
        return Done.Success;
    }
}
