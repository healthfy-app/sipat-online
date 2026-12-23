using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Writes to the history what was decided about a request, or done to the HR list; it is saved with what was done.</summary>
public sealed class SignupDeskHistory(ICurrentActor actor, ITenantContext tenantContext, IAuditTrail audit, TimeProvider clock)
{
    public Task RequestAsync(string action, Guid requestId, CancellationToken cancellationToken) =>
        WriteAsync(action, "signup_request", requestId.ToString("D"), cancellationToken);

    public Task RosterAsync(string action, string subject, CancellationToken cancellationToken) => WriteAsync(action, "signup_roster", subject, cancellationToken);

    private Task WriteAsync(string action, string subjectType, string subject, CancellationToken cancellationToken) =>
        audit.WriteAsync(new AuditRecord(actor.UserId ?? AuditActors.System, tenantContext.CurrentTenantId, action, subjectType, subject, clock.GetUtcNow()), cancellationToken);
}
