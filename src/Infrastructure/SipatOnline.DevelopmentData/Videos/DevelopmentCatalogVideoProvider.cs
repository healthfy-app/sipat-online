using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Playback;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.DevelopmentData.Videos;

/// <summary>
/// The videos of the library in development: always through the API, never by a signed link, with the session kept in memory.
/// What is not of the library is one of the samples.
/// </summary>
public sealed class DevelopmentCatalogVideoProvider(IPlayableVideos videos, DevelopmentSampleVideoProvider samples) : IVideoPlaybackProvider
{
    public async Task<Result<PlaybackSession>> CreateSessionAsync(
        string providerAssetReference, Guid participantId, Guid lessonId, CancellationToken cancellationToken)
    {
        if (LessonReference.TryParseExternal(providerAssetReference, out var provider, out var externalId))
        {
            return await videos.FindExternalAsync(provider, externalId, cancellationToken) is { DurationMilliseconds: > 0 } external
                ? samples.Open(string.Empty, string.Empty, external.DurationMilliseconds, participantId, lessonId, [])
                : PlaybackErrors.VideoNotFound;
        }

        if (!LessonReference.IsLibrary(providerAssetReference))
        {
            return await samples.CreateSessionAsync(providerAssetReference, participantId, lessonId, cancellationToken);
        }

        if (LessonReference.LibraryVideo(providerAssetReference) is not { } videoId) return PlaybackErrors.ReferenceInvalid;
        if (await videos.FindAsync(videoId, cancellationToken) is not { } video) return PlaybackErrors.VideoNotFound;
        if (!video.IsReady) return PlaybackErrors.NotReady;

        var sources = PlaybackSources.Through(video, lessonId);
        return samples.Open(PlaybackSources.Standard(sources), video.ContentType, video.DurationMilliseconds, participantId, lessonId, sources);
    }
}
