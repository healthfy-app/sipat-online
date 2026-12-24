using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>A company whose trainings are all alike: they end at <paramref name="endsAt"/>, and hold the same content.</summary>
internal sealed class OneTraining(DateTimeOffset endsAt) : IProgramTrainings
{
    public Task<Result<ProgramTraining>> FindAsync(Guid tenantId, Guid sipatId, bool changes, CancellationToken cancellationToken) =>
        Task.FromResult(Result<ProgramTraining>.Success(new ProgramTraining(sipatId, tenantId, Guid.NewGuid(), false, true, endsAt.AddDays(-5), endsAt)));

    /// <summary>The content of the training.</summary>
    public Guid CourseId { get; } = Guid.NewGuid();

    /// <summary>The trainings deleted a moment ago.</summary>
    public HashSet<Guid> Gone { get; } = [];

    /// <summary>The trainings the database fails to read.</summary>
    public HashSet<Guid> Broken { get; } = [];

    public Task<Guid?> CourseOfAsync(Guid sipatId, CancellationToken cancellationToken) =>
        Broken.Contains(sipatId) ? throw new InvalidOperationException("Broken.") : Task.FromResult<Guid?>(Gone.Contains(sipatId) ? null : CourseId);

    public Task HoldAsync(Guid sipatId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<DomainError?> PublishAsync(Guid sipatId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<DomainError?> SetPeriodAsync(Guid sipatId, DateTimeOffset startsAt, DateTimeOffset endsAt, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<ProgramUse> HoldUseAsync(Guid sipatId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task DeleteAsync(ProgramTraining training, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<bool> HasForeignGamesAsync(IReadOnlyCollection<Guid> gameIds, Guid tenantId, CancellationToken cancellationToken) => throw new NotSupportedException();
}
