using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Games;

/// <summary>Where the games are in a training: between its videos, and in the middle of them.</summary>
public interface IGamePlacements
{
    /// <summary>Replaces the games between the videos, in this order.</summary>
    Task SetBetweenVideosAsync(Guid courseId, IReadOnlyList<CourseModulePlacement> placements, CancellationToken cancellationToken);

    /// <summary>Replaces the games in the middle of a video, inside this training alone.</summary>
    Task SetInTheMiddleAsync(Guid courseId, Guid videoId, IReadOnlyList<VideoCheckpoint> checkpoints, CancellationToken cancellationToken);
}
