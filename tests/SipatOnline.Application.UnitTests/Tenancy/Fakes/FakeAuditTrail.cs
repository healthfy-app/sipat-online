using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>Keeps every record, and notes "audit:action" in the journal it shares with the store, to show what came first.</summary>
internal sealed class FakeAuditTrail(List<string> journal) : IAuditTrail
{
    public List<AuditRecord> Records { get; } = [];

    public void Queue(AuditRecord record)
    {
        Records.Add(record);
        journal.Add("audit:" + record.Action);
    }

    public Task KeepAsync(AuditRecord record, CancellationToken cancellationToken)
    {
        Queue(record);
        return Task.CompletedTask;
    }
}
