using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Application.Programs.Launching;

namespace SipatOnline.Application.UnitTests.Learning.Programs;

/// <summary>A training goes out with its days, or stays as it was.</summary>
public sealed class ProgramReleaseTests
{
    private static readonly DomainError Refusal = new("test.refused", "Não pode.");
    private readonly List<string> journal = [];

    [Fact]
    public async Task It_is_held_published_and_delivered_in_one_transaction()
    {
        var result = await ReleaseAsync(Training());

        Assert.True(result.IsSuccess);
        Assert.Equal(["begin", "hold", "begin", "hold", "publish", "audit:sipat.published", "commit", "deliver", "audit:learning.sipat.launched", "commit"], journal);
    }

    [Fact]
    public void The_history_says_what_became_of_the_days()
    {
        Assert.Equal("3 dias: 1 novo, 2 atualizados, 0 iguais", ProgramWords.Of(new ProgramApplication(3, 1, 2, 0)));
        Assert.Equal("1 dia: 0 novos, 0 atualizados, 1 igual", ProgramWords.Of(new ProgramApplication(1, 0, 0, 1)));
    }

    [Fact]
    public async Task One_already_out_only_gets_its_days()
    {
        await ReleaseAsync(Training(published: true));

        Assert.Equal(["begin", "hold", "deliver", "audit:learning.sipat.launched", "commit"], journal);
    }

    [Fact]
    public async Task Days_that_cannot_be_delivered_leave_it_as_it_was()
    {
        var result = await ReleaseAsync(Training(), delivery: Refusal);

        Assert.Equal(Refusal, result.Error);
        // the publication had joined the transaction, which ends without its commit
        Assert.Equal("deliver", journal[^1]);
    }

    [Fact]
    public async Task One_that_may_not_go_out_has_no_day_delivered()
    {
        var result = await ReleaseAsync(Training(), publication: Refusal);

        Assert.Equal(Refusal, result.Error);
        Assert.DoesNotContain("deliver", journal);
        Assert.DoesNotContain("commit", journal);
    }

    private Task<Result<ProgramApplication>> ReleaseAsync(ProgramTraining training, DomainError? publication = null, DomainError? delivery = null)
    {
        var trainings = new JournaledTrainings(journal) { Refused = publication };
        var lines = new AuditLines(new FakeCurrentActor(PlatformRoles.ClientAdmin, Guid.NewGuid().ToString()), new FakeTenantContext(training.TenantId), TimeProvider.System);
        var change = new ProgramChange(new AuditedChange(new FakeUnitOfWork(journal), new FakeAuditTrail(journal)), lines, trainings);
        return new ProgramRelease(trainings, change, new FakeProgramDelivery(journal, delivery))
            .ReleaseAsync(training, _ => Task.FromResult(Result<ProgramLaunch>.Success(new ProgramLaunch(training, []))), default);
    }

    private static ProgramTraining Training(bool published = false) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Cancelled: false, published, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(5));
}
