using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Playback;

/// <summary>Opens the playback of a video for a participant.</summary>
public interface IVideoPlaybackProvider
{
    Task<Result<PlaybackSession>> CreateSessionAsync(
        string providerAssetReference,
        Guid participantId,
        Guid lessonId,
        CancellationToken cancellationToken);
}
