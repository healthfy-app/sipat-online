namespace SipatOnline.Learning.Application.Playback;

public sealed record PlaybackSession(
    string Url,
    string? ContentType,
    DateTimeOffset ExpiresAt,
    Guid SessionId,
    bool IsDevelopmentDemo,
    IReadOnlyList<PlaybackSource>? Sources = null,
    IReadOnlyList<PlaybackCaption>? Captions = null,
    IReadOnlyList<PlaybackAudioTrack>? AudioTracks = null,
    string? SignLanguageUrl = null);
