namespace SipatOnline.Learning.Application.Captions;

/// <summary>The dub of one video in one language; <paramref name="HasAudio"/>: there is sound to play (old, while a new one is made).</summary>
/// <param name="Voice">What it was asked in: "each", "female" or "male".</param>
/// <param name="People">Who speaks, when it is a voice for each person. Empty: nobody was told apart (yet).</param>
public sealed record VideoDubState(
    string Language, string Label, string Status, bool HasAudio, string? Error, string? Speaker, string Voice, IReadOnlyList<VideoDubPerson> People);
