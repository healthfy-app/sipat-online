using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Reach;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>Whoever asks reaches every training of the company.</summary>
internal sealed class FakeReachedTrainings : IReachedTrainings
{
    public Task<DomainError?> RefuseSeeingAsync(Guid tenantId, Guid sipatId, CancellationToken token) => Task.FromResult<DomainError?>(null);

    public Task<DomainError?> RefuseChangingAsync(Guid tenantId, Guid sipatId, CancellationToken token) => Task.FromResult<DomainError?>(null);

    public Task<IReadOnlySet<Guid>?> VisibleIdsAsync(Guid tenantId, CancellationToken token) => Task.FromResult<IReadOnlySet<Guid>?>(null);
}
