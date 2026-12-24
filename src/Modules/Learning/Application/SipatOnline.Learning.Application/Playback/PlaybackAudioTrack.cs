namespace SipatOnline.Learning.Application.Playback;

/// <summary>
/// The dubbed sound of the video in one language: one audio file, played in step with the picture.
/// <paramref name="FallbackUrl"/> is the same file handed over by the API itself, for a network that does not reach the
/// storage the <paramref name="Url"/> sends the player to; null when there is no storage in the way.
/// </summary>
public sealed record PlaybackAudioTrack(string Url, string Language, string Label, string? FallbackUrl = null);
