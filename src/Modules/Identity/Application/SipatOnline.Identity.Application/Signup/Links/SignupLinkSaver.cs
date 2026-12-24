using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup.Links;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>Saves a link with what was done to it in the history, and shows it as it is now.</summary>
public sealed class SignupLinkSaver(ISignupLinkStore links, AuditedChange audited, AuditLines lines, ISignupDeskQueries desk, SignupLinkViews views)
{
    public Task<Result<SignupLinkView>> AddAsync(SignupLinkRecord link, CancellationToken cancellationToken) =>
        SaveAsync(link, token => links.AddAsync(link, token), SignupAuditActions.LinkCreated, cancellationToken);

    public Task<Result<SignupLinkView>> UpdateAsync(SignupLinkRecord link, string action, CancellationToken cancellationToken) =>
        SaveAsync(link, token => links.UpdateAsync(link, token), action, cancellationToken);

    private async Task<Result<SignupLinkView>> SaveAsync(
        SignupLinkRecord link, Func<CancellationToken, Task<Result<Done>>> save, string action, CancellationToken cancellationToken)
    {
        var saved = await audited.RunAsync(save, _ => lines.SignupLink(link.TenantId, action, link.Id), cancellationToken);
        if (!saved.IsSuccess) return saved.Error;
        return Result<SignupLinkView>.Success(views.Link(link, await desk.WaitingAsync(link.Id, cancellationToken)));
    }
}
