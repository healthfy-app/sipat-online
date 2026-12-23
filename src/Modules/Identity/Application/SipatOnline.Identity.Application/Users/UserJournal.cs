using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Users;

/// <summary>The transaction a change to accounts runs in, and its line in the company's history.</summary>
public sealed class UserJournal(
    IApplicationUnitOfWork unitOfWork,
    IAuditTrail audit,
    ITenantContext tenantContext,
    ICurrentActor actor,
    TimeProvider clock)
{
    private const string Subject = "user";

    public Task<IApplicationTransaction> BeginAsync(CancellationToken cancellationToken) =>
        unitOfWork.BeginTransactionAsync(cancellationToken);

    /// <summary>What <paramref name="actorId"/> did to the account. It is saved with the next save of the request.</summary>
    public Task WriteAsync(string actorId, TenantId tenantId, string action, Guid userId, CancellationToken cancellationToken) =>
        audit.WriteAsync(
            new AuditRecord(actorId, tenantId, action, Subject, userId.ToString("D"), clock.GetUtcNow()),
            cancellationToken);

    /// <summary>The same, by whoever is asking (the system, when nobody is), in the company of the request.</summary>
    public Task WriteAsync(string action, Guid userId, CancellationToken cancellationToken) =>
        WriteAsync(action, userId, clock.GetUtcNow(), cancellationToken);

    /// <summary>The same, at the moment the change was made.</summary>
    public Task WriteAsync(string action, Guid userId, DateTimeOffset at, CancellationToken cancellationToken) =>
        audit.WriteAsync(
            new AuditRecord(actor.UserId ?? AuditActors.System, tenantContext.CurrentTenantId, action, Subject, userId.ToString("D"), at),
            cancellationToken);

    /// <summary>What was done to many accounts at once, by whoever is asking: the subject says what, and to how many.</summary>
    public Task WriteAsync(string action, string subjectId, CancellationToken cancellationToken) =>
        audit.WriteAsync(
            new AuditRecord(actor.UserId ?? AuditActors.System, tenantContext.CurrentTenantId, action, Subject, subjectId, clock.GetUtcNow()),
            cancellationToken);

    /// <summary>A unit given or taken, by whoever is asking: the subject is the person and the unit.</summary>
    public Task WriteCoordinationAsync(string action, TenantId tenantId, Guid userId, Guid unitId, CancellationToken cancellationToken) =>
        audit.WriteAsync(
            new AuditRecord(actor.UserId ?? AuditActors.System, tenantId, action, Subject, $"{userId:D}:{unitId:D}", clock.GetUtcNow()),
            cancellationToken);
}
