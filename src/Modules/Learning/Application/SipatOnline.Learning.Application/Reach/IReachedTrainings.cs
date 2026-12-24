using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Reach;

/// <summary>Whether whoever asks reaches a training of the company: to see it, or to change it.</summary>
public interface IReachedTrainings
{
    /// <summary>Why they cannot see it (it does not exist for them), or null.</summary>
    Task<DomainError?> RefuseSeeingAsync(Guid tenantId, Guid sipatId, CancellationToken token);

    /// <summary>Why they cannot change it (not seen, not theirs, or ended), or null.</summary>
    Task<DomainError?> RefuseChangingAsync(Guid tenantId, Guid sipatId, CancellationToken token);

    /// <summary>The trainings of the company they see; null is every one of them.</summary>
    Task<IReadOnlySet<Guid>?> VisibleIdsAsync(Guid tenantId, CancellationToken token);
}
