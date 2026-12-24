using SipatOnline.Learning.Application.Captions.Translations;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>
/// How far the library is: every video of ours, and how many already have subtitles. <paramref name="Waiting"/> counts
/// every video still without subtitles; <paramref name="Asked"/> only those asked for by hand (with
/// <paramref name="AutoCaption"/> off, the only ones the queue will caption).
/// </summary>
public sealed record VideoCaptionProgress(
    bool Configured,
    bool AutoCaption,
    bool Paused,
    int Total,
    int Captioned,
    int WithoutSpeech,
    int Failed,
    int Waiting,
    int Asked,
    Guid? CurrentVideoId,
    string? CurrentTitle,
    DateTimeOffset? CurrentSince,
    string? CurrentLanguage,
    IReadOnlyList<CaptionTranslationProgress> Translations,
    // Workers AI said "not now": the queue waits until then; daily: the free allocation of the day is used up
    DateTimeOffset? HeldUntil = null,
    bool HeldDaily = false);
