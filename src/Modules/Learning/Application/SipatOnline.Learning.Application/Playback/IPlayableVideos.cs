using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Playback;

/// <summary>The videos of the library, as the player needs them.</summary>
public interface IPlayableVideos
{
    Task<PlayableVideo?> FindAsync(Guid videoId, CancellationToken cancellationToken);

    /// <summary>The YouTube or Vimeo video the library keeps with this id.</summary>
    Task<PlayableVideo?> FindExternalAsync(VideoProvider provider, string externalId, CancellationToken cancellationToken);

    Task<VideoLanguages> LanguagesAsync(Guid videoId, CancellationToken cancellationToken);
}
