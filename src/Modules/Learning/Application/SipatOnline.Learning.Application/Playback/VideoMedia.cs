namespace SipatOnline.Learning.Application.Playback;

/// <summary>
/// What a player needs of a video: where its file is in each version, its subtitles and its dubs. It says nothing of who
/// watches: that is of the session (<see cref="PlaybackSession"/>), and who only looks opens none.
/// </summary>
/// <param name="Url">The version every video has, for a player that knows nothing of versions; empty when it plays from its own site.</param>
/// <param name="IsDevelopmentDemo">A development machine plays it.</param>
public sealed record VideoMedia(
    Guid VideoId,
    long DurationMilliseconds,
    string Url,
    string? ContentType,
    IReadOnlyList<PlaybackSource> Sources,
    IReadOnlyList<PlaybackCaption>? Captions = null,
    IReadOnlyList<PlaybackAudioTrack>? AudioTracks = null,
    string? SignLanguageUrl = null,
    bool IsDevelopmentDemo = false)
{
    /// <summary>A YouTube or Vimeo video: there is no file of ours to hand over, the provider's own player shows it.</summary>
    public static VideoMedia Elsewhere(PlayableVideo video) => new(video.Id, video.DurationMilliseconds, string.Empty, null, []);
}
