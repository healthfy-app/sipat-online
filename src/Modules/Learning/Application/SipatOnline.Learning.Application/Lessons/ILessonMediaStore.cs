using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Learning.Application.Lessons;

public interface ILessonMediaStore
{
    /// <summary>
    /// The ready catalog video of a lesson of the company, in the track's current revision, of a day that has opened,
    /// assigned to the participant and not revoked, of a training the freeze does not leave out; null when any of that
    /// does not hold.
    /// </summary>
    Task<LessonMedia?> FindAssignedCatalogMediaAsync(
        Guid tenantId, Guid participantId, Guid lessonId, TrainingFreeze freeze, CancellationToken cancellationToken);
}
