using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Application.UnitTests.Tenancy.Companies.Fakes;

/// <summary>Keeps every record, and notes "audit:action" in the journal it shares with the store, to show what came first.</summary>
internal sealed class FakeAuditTrail(List<string> journal) : IAuditTrail
{
    public List<AuditRecord> Records { get; } = [];

    public Task WriteAsync(AuditRecord record, CancellationToken cancellationToken)
    {
        Records.Add(record);
        journal.Add("audit:" + record.Action);
        return Task.CompletedTask;
    }
}
