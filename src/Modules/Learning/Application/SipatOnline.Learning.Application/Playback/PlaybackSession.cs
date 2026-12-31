using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Learning.Application.Playback;

/// <summary>A video opened to be watched: what the player needs of it, and the session that says how much of it was.</summary>
public sealed record PlaybackSession(
    string Url,
    string? ContentType,
    DateTimeOffset ExpiresAt,
    Guid SessionId,
    bool IsDevelopmentDemo,
    IReadOnlyList<PlaybackSource>? Sources = null,
    IReadOnlyList<PlaybackCaption>? Captions = null,
    IReadOnlyList<PlaybackAudioTrack>? AudioTracks = null,
    string? SignLanguageUrl = null)
{
    public static PlaybackSession Of(VideoMedia media, PlaybackGrant grant) => new(
        media.Url, media.ContentType, grant.ExpiresAt, grant.Id, media.IsDevelopmentDemo, media.Sources, media.Captions, media.AudioTracks,
        media.SignLanguageUrl);
}
