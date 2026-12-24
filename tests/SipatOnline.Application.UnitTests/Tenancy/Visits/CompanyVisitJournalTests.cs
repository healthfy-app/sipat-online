using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Visits;

namespace SipatOnline.Application.UnitTests.Tenancy.Visits;

/// <summary>A visit is remembered only once its line is in the history: a line that failed does not leave the day without one.</summary>
public sealed class CompanyVisitJournalTests
{
    private readonly TenantId company = TenantId.New();
    private readonly KnownVisits recent = new();
    private readonly BrokenTrail audit = new();

    [Fact]
    public async Task A_visit_is_written_once_and_remembered()
    {
        await EnterAsync();
        await EnterAsync();

        var line = Assert.Single(audit.Records);
        Assert.Equal(("operator-1", (TenantId?)company, "tenant.entered", "operation"), (line.ActorId, line.TenantId, line.Action, line.SubjectType));
        Assert.True(recent.IsKnown("operator-1", company));
    }

    [Fact]
    public async Task A_visit_whose_line_failed_is_not_remembered_and_the_next_request_writes_it()
    {
        audit.IsBroken = true;
        await Assert.ThrowsAsync<InvalidOperationException>(EnterAsync);
        Assert.False(recent.IsKnown("operator-1", company));

        audit.IsBroken = false;
        await EnterAsync();
        Assert.Single(audit.Records);
    }

    private Task EnterAsync() => new CompanyVisitJournal(recent, audit, FakeCurrentActor.Operator, new FixedClock(CompanyScene.Now))
        .WriteAsync(new VisitCompanyCommand(company, Partner: null), CancellationToken.None);

    private sealed class KnownVisits : IRecentVisits
    {
        private readonly HashSet<(string, TenantId)> known = [];

        public bool IsKnown(string visitor, TenantId company) => known.Contains((visitor, company));

        public void Remember(string visitor, TenantId company) => known.Add((visitor, company));
    }

    /// <summary>The history, which may be out of reach.</summary>
    private sealed class BrokenTrail : IAuditTrail
    {
        public bool IsBroken { get; set; }

        public List<AuditRecord> Records { get; } = [];

        public void Queue(AuditRecord record)
        {
            if (IsBroken) throw new InvalidOperationException("The database did not answer.");
            Records.Add(record);
        }

        public Task KeepAsync(AuditRecord record, CancellationToken cancellationToken)
        {
            Queue(record);
            return Task.CompletedTask;
        }
    }
}
