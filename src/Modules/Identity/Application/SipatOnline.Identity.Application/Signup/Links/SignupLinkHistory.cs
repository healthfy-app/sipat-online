using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>Writes to the history what was done to a link; it is saved with the link.</summary>
public sealed class SignupLinkHistory(ICurrentActor actor, ITenantContext tenantContext, IAuditTrail audit, TimeProvider clock)
{
    public Task WriteAsync(Guid linkId, string action, CancellationToken cancellationToken) =>
        audit.WriteAsync(new AuditRecord(actor.UserId ?? AuditActors.System, tenantContext.CurrentTenantId, action, "signup_link", linkId.ToString("D"), clock.GetUtcNow()),
            cancellationToken);
}
