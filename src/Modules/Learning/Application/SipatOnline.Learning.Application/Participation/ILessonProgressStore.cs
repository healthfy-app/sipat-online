using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>What the participants watched of each video, written one save at a time.</summary>
public interface ILessonProgressStore
{
    /// <summary>
    /// The participant's progress in the video, held until the end of the caller's transaction: a save that reads it next
    /// waits for this one. Null when they have not started it.
    /// </summary>
    Task<LearningProgress?> HoldAsync(TenantId tenantId, Guid participantId, Guid lessonId, CancellationToken cancellationToken);

    /// <summary>The day does not change until the caller's transaction ends: for a first save, whose video must still be in it.</summary>
    Task HoldDayAsync(Guid trackId, CancellationToken cancellationToken);

    /// <summary>
    /// Creates the progress right away. False when nothing was written: it was created at the same moment by another request
    /// (two tabs, a resend), or the video left the day.
    /// </summary>
    Task<bool> TryAddAsync(LearningProgress progress, CancellationToken cancellationToken);

    /// <summary>Writes a progress just held, with the commit of the caller's transaction.</summary>
    void Save(LearningProgress progress);
}
