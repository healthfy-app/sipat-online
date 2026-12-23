using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Application.UnitTests.Auditing;

/// <summary>The change, its lines and the commit, in this order and all or nothing.</summary>
public sealed class AuditedChangeTests
{
    private readonly List<string> journal = [];
    private readonly FakeAuditTrail audit;

    public AuditedChangeTests() => audit = new FakeAuditTrail(journal);

    [Fact]
    public async Task Each_thing_that_changed_leaves_a_line_and_they_are_kept_together()
    {
        var result = await Change(["a", "b"]);

        Assert.True(result.IsSuccess);
        Assert.Equal(["a", "b"], audit.Records.Select(record => record.SubjectId));
        Assert.Equal("begin", journal[0]);
        Assert.Equal("commit", journal[^1]);
    }

    [Fact]
    public async Task Nothing_changed_leaves_no_line_and_is_no_refusal()
    {
        Assert.True((await Change([])).IsSuccess);
        Assert.Empty(audit.Records);
        Assert.Equal(["begin", "commit"], journal);
    }

    [Fact]
    public async Task A_refused_change_is_taken_back_without_a_line()
    {
        var refusal = new DomainError("test.refused", "Não pode.");
        var result = await new AuditedChange(new FakeUnitOfWork(journal), audit)
            .RunAsync(_ => Task.FromResult(Result<Done>.Failure(refusal)), _ => Line("a"), CancellationToken.None);

        Assert.Equal(refusal, result.Error);
        Assert.Empty(audit.Records);
        Assert.Equal(["begin"], journal);
    }

    private Task<Result<IReadOnlyList<string>>> Change(IReadOnlyList<string> changed) =>
        new AuditedChange(new FakeUnitOfWork(journal), audit).RunAsync(
            _ => Task.FromResult(Result<IReadOnlyList<string>>.Success(changed)),
            things => [.. things.Select(Line)],
            CancellationToken.None);

    private static AuditRecord Line(string thing) => new(AuditActors.System, null, "test.changed", "thing", thing, DateTimeOffset.UnixEpoch);
}
