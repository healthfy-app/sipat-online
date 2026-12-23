namespace SipatOnline.Learning.Application.Playback;

/// <summary>
/// One address of the same video; <paramref name="Quality"/> is "1080p", "720p", "480p" or null for a single version.
/// <paramref name="FallbackUrl"/> is the same file through the API, for a network that does not reach the storage the
/// <paramref name="Url"/> points to; null when the <paramref name="Url"/> already is the API.
/// </summary>
public sealed record PlaybackSource(string Url, string? Quality, string? FallbackUrl = null);
