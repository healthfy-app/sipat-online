using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Infrastructure.Auditing;

public sealed class EfAuditTrail(PlatformDbContext dbContext) : IAuditTrail
{
    public void Queue(AuditRecord record) => dbContext.AuditEntries.Add(Row(record));

    public Task KeepAsync(AuditRecord record, CancellationToken cancellationToken)
    {
        Queue(record);
        return dbContext.SaveChangesAsync(cancellationToken);
    }

    private static AuditEntryEntity Row(AuditRecord record) => new()
    {
        Id = Guid.NewGuid(),
        ActorId = record.ActorId,
        TenantId = record.TenantId?.Value,
        Action = record.Action,
        SubjectType = record.SubjectType,
        SubjectId = record.SubjectId,
        OccurredAt = record.OccurredAt,
        Detail = record.Detail
    };
}
