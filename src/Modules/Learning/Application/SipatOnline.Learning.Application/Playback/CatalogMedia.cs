using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Captions;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Playback;

/// <summary>The videos of the library, and the YouTube and Vimeo ones that count, as a player needs them.</summary>
public sealed class CatalogMedia(IPlayableVideos videos, PlaybackSources sources) : IVideoMediaProvider
{
    public async Task<Result<VideoMedia>> FindAsync(Guid lessonId, string reference, IDayDoor door, CancellationToken cancellationToken)
    {
        if (LessonReference.TryParseExternal(reference, out var provider, out var externalId))
        {
            // without its length there is nothing to check what is watched against
            return await videos.FindExternalAsync(provider, externalId, cancellationToken) is { DurationMilliseconds: > 0 } external
                ? Result<VideoMedia>.Success(VideoMedia.Elsewhere(external))
                : PlaybackErrors.Unavailable;
        }

        if (LessonReference.LibraryVideo(reference) is not { } videoId ||
            await videos.FindAsync(videoId, cancellationToken) is not { } video)
        {
            return PlaybackErrors.Unavailable;
        }

        return video.IsReady ? await OfAsync(video, door.Video(lessonId, video.Id), cancellationToken) : PlaybackErrors.NotReady;
    }

    private async Task<Result<VideoMedia>> OfAsync(PlayableVideo video, VideoFileAddresses files, CancellationToken cancellationToken)
    {
        var versions = await sources.OfAsync(video, files, cancellationToken);
        var languages = await videos.LanguagesAsync(video.Id, cancellationToken);
        return Result<VideoMedia>.Success(new VideoMedia(
            video.Id, video.DurationMilliseconds, PlaybackSources.Standard(versions), video.ContentType, versions,
            Captions(files, languages.Subtitles), AudioTracks(files, languages.Dubs, versions.Any(version => version.FallbackUrl is not null)),
            languages.Subtitles.Contains(CaptionLanguages.SignLanguage) ? files.Captions(CaptionLanguages.SignLanguage) : null));
    }

    /// <summary>The subtitles in the order of the player's menu: Portuguese first. Libras is not one of them: it is signed, never read.</summary>
    private static PlaybackCaption[] Captions(VideoFileAddresses files, IEnumerable<string> languages) => languages
        .Where(language => language != CaptionLanguages.SignLanguage)
        .OrderBy(language => language == CaptionLanguages.Portuguese ? 0 : 1).ThenBy(language => language, StringComparer.Ordinal)
        .Select(language => new PlaybackCaption(files.Captions(language), language, CaptionWords.NameOf(language)))
        .ToArray();

    /// <param name="fromStorage">The files come from a storage by link, and some networks do not reach it.</param>
    private static PlaybackAudioTrack[] AudioTracks(VideoFileAddresses files, IEnumerable<string> languages, bool fromStorage) => languages
        .Where(language => DubLanguages.RenditionOf(language) is not null)
        .Select(language => new PlaybackAudioTrack(
            files.Audio(language), language, CaptionWords.NameOf(language), fromStorage ? files.Audio(language, viaServer: true) : null))
        .ToArray();
}
