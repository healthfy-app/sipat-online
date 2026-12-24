using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The trainings of a company, as what is done to them: every hold, publication and new period goes to the journal.</summary>
internal sealed class JournaledTrainings(List<string> journal) : IProgramTrainings
{
    /// <summary>The training there is; none, and whoever asks for it hears that.</summary>
    public ProgramTraining? Training { get; set; }

    /// <summary>The others of the company, there to be read.</summary>
    public List<ProgramTraining> Others { get; } = [];

    /// <summary>Why it may not go out; null, it goes.</summary>
    public DomainError? Refused { get; set; }

    /// <summary>What was made of it.</summary>
    public ProgramUse Use { get; set; } = new(Delivered: false, Started: false);

    /// <summary>What another person ends up doing to the training while this one waits for their turn, at the first hold.</summary>
    public Action? WhileWaiting { get; set; }

    public Task<Result<ProgramTraining>> FindAsync(Guid tenantId, Guid sipatId, bool changes, CancellationToken cancellationToken) =>
        Task.FromResult(At(sipatId) is { } training ? Result<ProgramTraining>.Success(training) : ProgramErrors.NotFound);

    public Task HoldAsync(Guid sipatId, CancellationToken cancellationToken)
    {
        journal.Add("hold");
        var other = WhileWaiting;
        WhileWaiting = null;
        other?.Invoke();
        return Task.CompletedTask;
    }

    public Task<DomainError?> PublishAsync(Guid sipatId, CancellationToken cancellationToken)
    {
        journal.Add("publish");
        return Task.FromResult(Refused);
    }

    public Task<DomainError?> SetPeriodAsync(Guid sipatId, DateTimeOffset startsAt, DateTimeOffset endsAt, CancellationToken cancellationToken)
    {
        journal.Add("period");
        Training = Training! with { StartsAt = startsAt, EndsAt = endsAt };
        return Task.FromResult<DomainError?>(null);
    }

    public Task<bool> HasForeignGamesAsync(IReadOnlyCollection<Guid> gameIds, Guid tenantId, CancellationToken cancellationToken) => Task.FromResult(false);

    public Task<Guid?> CourseOfAsync(Guid sipatId, CancellationToken cancellationToken) => Task.FromResult(At(sipatId)?.CourseId);

    public Task<ProgramUse> HoldUseAsync(Guid sipatId, CancellationToken cancellationToken)
    {
        journal.Add("hold:days");
        return Task.FromResult(Use);
    }

    public Task DeleteAsync(ProgramTraining training, CancellationToken cancellationToken)
    {
        journal.Add("delete");
        Training = null;
        return Task.CompletedTask;
    }

    private ProgramTraining? At(Guid sipatId) => Others.Find(other => other.Id == sipatId) ?? Training;
}
