using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>The days a participant was given.</summary>
public interface IDeliveredDays
{
    /// <summary>Every one of them, the latest given first; without the ones of a training the freeze leaves out.</summary>
    Task<IReadOnlyList<DeliveredDay>> ListAsync(TenantId tenantId, Guid participantId, TrainingFreeze freeze, CancellationToken cancellationToken);

    /// <summary>One of them; null when it is not theirs, or has nothing published.</summary>
    Task<DeliveredDay?> FindAsync(TenantId tenantId, Guid participantId, Guid trackId, CancellationToken cancellationToken);

    /// <summary>The training of one of them, on the same terms and without reading what the day brings.</summary>
    Task<DeliveredDayTraining?> FindTrainingAsync(TenantId tenantId, Guid participantId, Guid trackId, CancellationToken cancellationToken);

    /// <summary>A video of one of them. One query: this runs on every save while a video plays.</summary>
    Task<LearningLessonContext?> FindLessonAsync(
        TenantId tenantId, Guid participantId, Guid trackId, Guid lessonId, CancellationToken cancellationToken);
}
