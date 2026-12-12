using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>The days of a training, kept as the Títulos of its content.</summary>
public interface IProgramDays
{
    Task<IReadOnlyList<ProgramDay>> ReadAsync(Guid courseId, CancellationToken cancellationToken);

    /// <summary>Writes the days (not saved yet): a day that was there keeps its Título, a new one gets its own, one taken out goes.</summary>
    Task WriteAsync(Guid courseId, IReadOnlyList<ProgramDay> days, CancellationToken cancellationToken);

    /// <summary>The games in the middle of the videos of one training, for the videos another one kept (not saved yet).</summary>
    Task CopyCheckpointsAsync(Guid fromCourseId, Guid toCourseId, IReadOnlySet<Guid> keptVideos, CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);
}
