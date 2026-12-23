namespace SipatOnline.Learning.Application.Captions;

/// <summary>
/// One video: <paramref name="Status"/> is None, Queued, Running, Ready, Disabled (made, turned off), Empty (no speech) or Failed;
/// <paramref name="HasCaptions"/> says whether there are subtitles to show (old ones stay while new ones are made).
/// </summary>
public sealed record VideoCaptionState(
    string Status, bool HasCaptions, string? Error, DateTimeOffset? UpdatedAt, bool Configured,
    IReadOnlyList<VideoCaptionTranslation> Translations,
    IReadOnlyList<VideoDubState> Dubs);
