namespace SipatOnline.Learning.Domain.Captions;

/// <summary>What the player shows at once: a few words, from one second of the video to another.</summary>
public sealed record CaptionCue(double Start, double End, string Text);
