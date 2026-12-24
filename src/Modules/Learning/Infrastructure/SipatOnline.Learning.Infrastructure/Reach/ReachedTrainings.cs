using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Reach;

namespace SipatOnline.Learning.Infrastructure.Reach;

/// <summary>The reach of whoever asks over the trainings (<see cref="TrainingReach"/>), as the use cases ask it.</summary>
public sealed class ReachedTrainings(TrainingReach trainings) : IReachedTrainings
{
    public async Task<DomainError?> RefuseSeeingAsync(Guid tenantId, Guid sipatId, CancellationToken token) =>
        await trainings.FindAsync(tenantId, sipatId, changes: false, token) is { IsSuccess: false } refused ? refused.Error : null;

    public async Task<DomainError?> RefuseChangingAsync(Guid tenantId, Guid sipatId, CancellationToken token) =>
        await trainings.FindToChangeAsync(tenantId, sipatId, token) is { IsSuccess: false } refused ? refused.Error : null;

    public Task<IReadOnlySet<Guid>?> VisibleIdsAsync(Guid tenantId, CancellationToken token) => trainings.VisibleIdsAsync(tenantId, token);
}
