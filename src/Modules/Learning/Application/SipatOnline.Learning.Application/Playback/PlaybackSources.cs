using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Playback;

/// <summary>
/// The addresses of a video, one for each version it has, the best first. R2 signs a link even for a file that is not
/// there, so only the versions that exist are asked for. A link to the storage comes with the same file through the API,
/// which the player turns to by itself when the viewer's network does not reach the storage.
/// </summary>
public sealed class PlaybackSources(IPlatformCourseVideoStorage storage, PlaybackOptions options)
{
    public async Task<IReadOnlyList<PlaybackSource>> OfAsync(PlayableVideo video, VideoFileAddresses files, CancellationToken cancellationToken)
    {
        var sources = new List<PlaybackSource>(3);
        foreach (var version in video.Versions)
        {
            var link = await storage.GetPlaybackUrlAsync(video.Id, version, options.LinkLifetime, cancellationToken);
            var through = Through(video, files, version);
            sources.Add(link is null
                ? through
                : new PlaybackSource(link.ToString(), through.Quality, files.File(Asked(version), viaServer: true)));
        }

        return sources;
    }

    /// <summary>The same versions, all of them through the API.</summary>
    public static IReadOnlyList<PlaybackSource> Through(PlayableVideo video, VideoFileAddresses files) =>
        video.Versions.Select(version => Through(video, files, version)).ToArray();

    /// <summary>The address of the version every video has: what a player that knows nothing of versions plays.</summary>
    public static string Standard(IReadOnlyList<PlaybackSource> sources) =>
        sources.Single(source => source.Quality is null || source.Quality == VideoRenditions.QualityOf(VideoRendition.Hd720)).Url;

    // a version is named only when there is another to choose
    private static PlaybackSource Through(PlayableVideo video, VideoFileAddresses files, VideoRendition version) =>
        new(files.File(Asked(version)), video.Versions.Count > 1 ? VideoRenditions.QualityOf(version) : null);

    // the 720p is what is given to whoever asks for no version
    private static string? Asked(VideoRendition version) => version == VideoRendition.Hd720 ? null : VideoRenditions.QualityOf(version);
}
