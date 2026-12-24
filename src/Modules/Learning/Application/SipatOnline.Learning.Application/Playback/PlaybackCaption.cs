namespace SipatOnline.Learning.Application.Playback;

/// <summary>The subtitles of the video in one language (WebVTT through the API); <paramref name="Language"/> as "pt-BR".</summary>
public sealed record PlaybackCaption(string Url, string Language, string Label);
