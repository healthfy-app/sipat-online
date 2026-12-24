using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Application.Reach;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>Whom and what whoever asks reaches: these people, and these trainings (null: every one).</summary>
internal sealed class FakeReach(IReadOnlySet<Guid> people, IReadOnlySet<Guid>? trainings = null) : IReachedPeople, IReachedTrainings
{
    public Task<bool> ReachesAsync(Guid tenantId, Guid participantId, CancellationToken token) => Task.FromResult(people.Contains(participantId));

    public Task<IReadOnlySet<Guid>?> VisibleIdsAsync(Guid tenantId, CancellationToken token) => Task.FromResult(trainings);

    public Task<DomainError?> RefuseSeeingAsync(Guid tenantId, Guid sipatId, CancellationToken token) =>
        Task.FromResult(trainings is null || trainings.Contains(sipatId) ? null : ProgramErrors.NotFound);

    public Task<DomainError?> RefuseChangingAsync(Guid tenantId, Guid sipatId, CancellationToken token) => RefuseSeeingAsync(tenantId, sipatId, token);
}
