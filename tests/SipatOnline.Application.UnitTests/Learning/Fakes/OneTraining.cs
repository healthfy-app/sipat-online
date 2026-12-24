using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>A company whose only training ends at <paramref name="endsAt"/>, whatever training is asked for.</summary>
internal sealed class OneTraining(DateTimeOffset endsAt) : IProgramTrainings
{
    public Task<Result<ProgramTraining>> FindAsync(Guid tenantId, Guid sipatId, bool changes, CancellationToken cancellationToken) =>
        Task.FromResult(Result<ProgramTraining>.Success(new ProgramTraining(sipatId, tenantId, Guid.NewGuid(), false, true, endsAt)));

    /// <summary>The content of the training.</summary>
    public Guid CourseId { get; } = Guid.NewGuid();

    public Task<Guid> CourseOfAsync(Guid sipatId, CancellationToken cancellationToken) => Task.FromResult(CourseId);

    public Task HoldAsync(Guid sipatId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<DomainError?> PublishAsync(Guid sipatId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<DomainError?> SetPeriodAsync(Guid sipatId, DateTimeOffset startsAt, DateTimeOffset endsAt, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<ProgramUse> HoldUseAsync(Guid sipatId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task DeleteAsync(ProgramTraining training, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<bool> HasForeignGamesAsync(IReadOnlyCollection<Guid> gameIds, Guid tenantId, CancellationToken cancellationToken) => throw new NotSupportedException();
}
