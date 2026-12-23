namespace SipatOnline.Learning.Domain.Captions;

/// <summary>One word heard in a piece of the sound, and when.</summary>
public sealed record SpeechWord(string Word, double Start, double End);
