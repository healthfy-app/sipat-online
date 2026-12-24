using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>Takes a link away. Who signed up by it stays.</summary>
public sealed class RemoveSignupLink(SignupLinkAccess access, ISignupLinkStore links, AuditedChange audited, AuditLines lines)
    : IUseCase<RemoveSignupLinkCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RemoveSignupLinkCommand command, CancellationToken cancellationToken)
    {
        var found = await access.FindAsync(command.Id, cancellationToken);
        if (!found.IsSuccess) return found.Error;
        var link = found.Value;
        return await audited.RunAsync(
            async token =>
            {
                await links.RemoveAsync(link.TenantId, link.Id, token);
                return Done.Success;
            },
            _ => lines.SignupLink(link.TenantId, SignupAuditActions.LinkRemoved, link.Id),
            cancellationToken);
    }
}
