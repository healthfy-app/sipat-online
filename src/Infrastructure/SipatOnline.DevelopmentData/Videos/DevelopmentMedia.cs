using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Application.Playback;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.DevelopmentData.Videos;

/// <summary>
/// The videos of a development machine: the ones of the library always through the API, never by a signed link, and the
/// public samples in the place of what is not of the library.
/// </summary>
public sealed class DevelopmentMedia(IPlayableVideos videos, PublicSampleVideos samples) : IVideoMediaProvider
{
    public async Task<Result<VideoMedia>> FindAsync(Guid lessonId, string reference, IDayDoor door, CancellationToken cancellationToken)
    {
        if (LessonReference.TryParseExternal(reference, out var provider, out var externalId))
        {
            return await videos.FindExternalAsync(provider, externalId, cancellationToken) is { DurationMilliseconds: > 0 } external
                ? Demo(VideoMedia.Elsewhere(external))
                : PlaybackErrors.VideoNotFound;
        }

        if (!LessonReference.IsLibrary(reference))
        {
            return samples.Find(reference) is { } sample
                ? Demo(new VideoMedia(Guid.Empty, sample.DurationMilliseconds, sample.Url, sample.ContentType, [new PlaybackSource(sample.Url, null)]))
                : PlaybackErrors.NotConfigured;
        }

        if (LessonReference.LibraryVideo(reference) is not { } videoId) return PlaybackErrors.ReferenceInvalid;
        if (await videos.FindAsync(videoId, cancellationToken) is not { } video) return PlaybackErrors.VideoNotFound;
        if (!video.IsReady) return PlaybackErrors.NotReady;

        var sources = PlaybackSources.Through(video, door.Video(lessonId, video.Id));
        return Demo(new VideoMedia(video.Id, video.DurationMilliseconds, PlaybackSources.Standard(sources), video.ContentType, sources));
    }

    private static Result<VideoMedia> Demo(VideoMedia media) => Result<VideoMedia>.Success(media with { IsDevelopmentDemo = true });
}
