using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>What a day of a training is built from: the games in the middle of each video, and where each game was put.</summary>
public interface IDayContentReads
{
    /// <summary>The games in the middle of each video, as the operation's models have them.</summary>
    Task<IReadOnlyDictionary<Guid, IReadOnlyList<VideoCheckpoint>>> CheckpointsFromModelsAsync(IReadOnlyCollection<Guid> videoIds, CancellationToken token);

    /// <summary>The games in the middle of a video, as the training has them.</summary>
    Task<IReadOnlyList<VideoCheckpoint>> CheckpointsInAsync(Guid courseId, Guid videoId, CancellationToken token);

    /// <summary>The videos of the training, in order.</summary>
    Task<IReadOnlyList<Guid>> VideosAsync(Guid courseId, CancellationToken token);

    /// <summary>The games of the training, each with how many of its videos come before it, in the editor's order.</summary>
    Task<IReadOnlyList<CourseModulePlacement>> GamesAsync(Guid courseId, CancellationToken token);
}
