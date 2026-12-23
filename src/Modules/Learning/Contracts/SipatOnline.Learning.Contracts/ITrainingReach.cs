using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Contracts;

/// <summary>Which trainings of the company whoever asks reaches: the administrator all of them, a coordinator the ones of their units.</summary>
public interface ITrainingReach
{
    /// <summary>The trainings of the company of the request they see; null is every one of them.</summary>
    Task<IReadOnlySet<Guid>?> SeenAsync(CancellationToken cancellationToken);

    /// <summary>Why a training is not theirs to change (it also reaches others), or null.</summary>
    Task<DomainError?> RefuseNotTheirsAsync(Guid companyId, Guid trainingId, CancellationToken cancellationToken);
}
