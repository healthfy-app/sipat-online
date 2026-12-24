namespace SipatOnline.Learning.Application.Captions;

/// <summary>One person of a dubbed video: the number, the voice ("female" or "male") and when they first speak, in seconds.</summary>
public sealed record VideoDubPerson(int Number, string Voice, double SpeaksAt);
