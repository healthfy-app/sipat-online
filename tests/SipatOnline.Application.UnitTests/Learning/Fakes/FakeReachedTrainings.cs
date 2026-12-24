using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Reach;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>Whoever asks reaches every training of the company.</summary>
internal sealed class FakeReachedTrainings : IReachedTrainings
{
    public Task<DomainError?> RefuseSeeingAsync(Guid tenantId, Guid sipatId, CancellationToken token) => Task.FromResult<DomainError?>(null);

    public Task<DomainError?> RefuseChangingAsync(Guid tenantId, Guid sipatId, CancellationToken token) => Task.FromResult<DomainError?>(null);

    public Task<IReadOnlySet<Guid>?> VisibleIdsAsync(Guid tenantId, CancellationToken token) => Task.FromResult<IReadOnlySet<Guid>?>(null);
}
