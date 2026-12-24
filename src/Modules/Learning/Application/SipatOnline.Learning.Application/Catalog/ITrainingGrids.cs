using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>What each training holds, read whole and changed whole: what a change makes of it is <see cref="TrainingGrid"/>'s to say.</summary>
public interface ITrainingGrids
{
    /// <summary>One with nothing in it when the training holds nothing yet.</summary>
    Task<TrainingGrid> FindAsync(Guid courseId, CancellationToken cancellationToken);

    /// <summary>Which of these ids are Títulos of another training.</summary>
    Task<IReadOnlySet<Guid>> TakenAsync(Guid courseId, IReadOnlyCollection<Guid> lessonIds, CancellationToken cancellationToken);

    /// <summary>
    /// Nobody else changes what the training holds until the caller's transaction ends: what is read of it after this stays
    /// so. The company's training that shows it is held first, so whoever saves its days, or puts it out, waits as well.
    /// </summary>
    Task HoldAsync(Guid courseId, CancellationToken cancellationToken);

    /// <summary>
    /// Holds it (<see cref="HoldAsync"/>), writes what the change makes of it (not saved yet) and says which videos are new in it. A video taken out takes its
    /// games in the middle with it: put back, it starts without them.
    /// </summary>
    Task<IReadOnlyList<Guid>> ChangeAsync(Guid courseId, Func<TrainingGrid, TrainingGrid> change, CancellationToken cancellationToken);
}
