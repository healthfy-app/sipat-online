using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The games in the middle of a video. They belong to a training: the same video elsewhere has its own.</summary>
public interface ITrainingCheckpoints
{
    /// <summary>Those of the videos of a training, each video's in time order.</summary>
    Task<IReadOnlyDictionary<Guid, IReadOnlyList<VideoCheckpoint>>> InAsync(Guid courseId, CancellationToken cancellationToken);

    /// <summary>Those these videos have in the operation's models, in any order.</summary>
    Task<IReadOnlyList<ModelCheckpoint>> InModelsAsync(IReadOnlyCollection<Guid> videoIds, CancellationToken cancellationToken);

    /// <summary>Replaces those of these videos in a training (not saved yet).</summary>
    Task SetAsync(Guid courseId, IReadOnlyDictionary<Guid, IReadOnlyList<VideoCheckpoint>> checkpoints, CancellationToken cancellationToken);
}
