using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Infrastructure.Auditing;

public sealed class EfAuditTrail(PlatformDbContext dbContext) : IAuditTrail
{
    public Task WriteAsync(AuditRecord record, CancellationToken cancellationToken)
    {
        dbContext.AuditEntries.Add(Row(record));
        return Task.CompletedTask;
    }

    public async Task WriteNowAsync(AuditRecord record, CancellationToken cancellationToken)
    {
        dbContext.AuditEntries.Add(Row(record));
        await dbContext.SaveChangesAsync(cancellationToken);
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
