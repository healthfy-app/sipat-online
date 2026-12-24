namespace SipatOnline.Learning.Application.Playback;

/// <summary>The dubbed sound of the video in one language: one audio file through the API, played in step with the picture.</summary>
public sealed record PlaybackAudioTrack(string Url, string Language, string Label);
