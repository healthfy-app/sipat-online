using SipatOnline.Learning.Application.Captions;

namespace SipatOnline.Learning.Application.Playback;

/// <summary>The languages a video can be read and heard in.</summary>
/// <param name="Subtitles">The ones with subtitles ready and turned on, Libras among them (<see cref="CaptionLanguages.SignLanguage"/>).</param>
/// <param name="Dubs">The ones with a dubbed sound: an old one stays while a new one is made.</param>
public sealed record VideoLanguages(IReadOnlyList<string> Subtitles, IReadOnlyList<string> Dubs);
