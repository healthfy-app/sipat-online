using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>Saves a link with what was done to it in the history, and shows it as it is now.</summary>
public sealed class SignupLinkSaver(ISignupLinkStore links, SignupLinkHistory history, ISignupDeskQueries desk, SignupLinkViews views)
{
    public async Task<Result<SignupLinkView>> SaveAsync(SignupLinkRecord link, string action, CancellationToken cancellationToken)
    {
        await history.WriteAsync(link.Id, action, cancellationToken);
        await links.SaveAsync(link, cancellationToken);
        return await ShownAsync(link, cancellationToken);
    }

    /// <summary>The same, for a new key: refused when another link took it a moment before.</summary>
    public async Task<Result<SignupLinkView>> SaveKeyAsync(SignupLinkRecord link, string action, CancellationToken cancellationToken)
    {
        await history.WriteAsync(link.Id, action, cancellationToken);
        return await links.SaveKeyAsync(link, cancellationToken)
            ? await ShownAsync(link, cancellationToken)
            : Result<SignupLinkView>.Failure(SignupLinkErrors.KeyTaken);
    }

    private async Task<Result<SignupLinkView>> ShownAsync(SignupLinkRecord link, CancellationToken cancellationToken) =>
        Result<SignupLinkView>.Success(views.Link(link, await desk.WaitingAsync(link.Id, cancellationToken)));
}
