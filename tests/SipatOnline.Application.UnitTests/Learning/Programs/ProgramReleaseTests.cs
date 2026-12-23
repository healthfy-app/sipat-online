using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Programs;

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
        Assert.Equal(["begin", "hold", "begin", "hold", "publish", "audit:sipat.published", "commit", "deliver", "commit"], journal);
    }

    [Fact]
    public async Task One_already_out_only_gets_its_days()
    {
        await ReleaseAsync(Training(published: true));

        Assert.Equal(["begin", "hold", "deliver", "commit"], journal);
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
        var (trainings, unitOfWork) = (new JournaledTrainings(journal) { Refused = publication }, new FakeUnitOfWork(journal));
        var change = new ProgramChange(new FakeCurrentActor(PlatformRoles.ClientAdmin, Guid.NewGuid().ToString()),
            new AuditedChange(unitOfWork, new FakeAuditTrail(journal)), trainings, TimeProvider.System);
        return new ProgramRelease(trainings, change, new Delivery(journal, delivery), unitOfWork).ReleaseAsync(training, [], default);
    }

    private static ProgramTraining Training(bool published = false) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Cancelled: false, published, DateTimeOffset.UtcNow.AddDays(5));

    private sealed class Delivery(List<string> journal, DomainError? refused) : IProgramDelivery
    {
        public Task<Result<ProgramApplication>> ApplyDaysAsync(
            Guid tenantId, Guid sipatId, IReadOnlyList<ProgramDay> days, Guid courseId, CancellationToken cancellationToken)
        {
            journal.Add("deliver");
            return Task.FromResult(refused is { } error
                ? Result<ProgramApplication>.Failure(error)
                : Result<ProgramApplication>.Success(new ProgramApplication(days.Count, 0, 0, 0)));
        }
    }
}
