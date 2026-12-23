using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The trainings of a company, as what is done to them: every hold and publication goes to the journal.</summary>
internal sealed class JournaledTrainings(List<string> journal) : IProgramTrainings
{
    /// <summary>Why it may not go out; null, it goes.</summary>
    public DomainError? Refused { get; set; }

    public Task HoldAsync(Guid sipatId, CancellationToken cancellationToken)
    {
        journal.Add("hold");
        return Task.CompletedTask;
    }

    public Task<DomainError?> PublishAsync(Guid sipatId, CancellationToken cancellationToken)
    {
        journal.Add("publish");
        return Task.FromResult(Refused);
    }

    public Task<Result<ProgramTraining>> FindAsync(Guid tenantId, Guid sipatId, bool changes, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<Guid> CourseOfAsync(Guid sipatId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<DomainError?> SetPeriodAsync(Guid sipatId, DateTimeOffset startsAt, DateTimeOffset endsAt, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<ProgramUse> UseAsync(Guid sipatId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task DeleteAsync(ProgramTraining training, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<bool> HasForeignGamesAsync(IReadOnlyCollection<Guid> gameIds, Guid tenantId, CancellationToken cancellationToken) => throw new NotSupportedException();
}
