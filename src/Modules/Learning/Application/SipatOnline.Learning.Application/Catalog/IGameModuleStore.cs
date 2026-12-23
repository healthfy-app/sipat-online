using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

public interface IGameModuleStore
{
    Task<IReadOnlyList<LibraryGameModule>> ListAsync(CancellationToken cancellationToken);

    Task<GameModule?> FindAsync(Guid moduleId, CancellationToken cancellationToken);

    Task AddAsync(GameModule module, CancellationToken cancellationToken);

    Task<bool> UpdateAsync(GameModule module, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(Guid moduleId, CancellationToken cancellationToken);

    Task<bool> AllExistAsync(IReadOnlyCollection<Guid> moduleIds, CancellationToken cancellationToken);

    /// <summary>Makes the given games count for the ranking, or stop counting; says how many changed.</summary>
    Task<int> SetCountsForRankingAsync(IReadOnlyCollection<Guid> moduleIds, bool counts, CancellationToken cancellationToken);

    Task SetCoursePlacementsAsync(
        Guid courseId,
        IReadOnlyList<CourseModulePlacement> placements,
        CancellationToken cancellationToken);

    /// <summary>The games in the middle of a video inside one training.</summary>
    Task SetVideoCheckpointsAsync(
        Guid courseId,
        Guid videoId,
        IReadOnlyList<VideoCheckpoint> checkpoints,
        CancellationToken cancellationToken);
}
