namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>One spoken sentence in the dub: its file, when it starts and how much faster it is played to fit.</summary>
public sealed record DubClip(string Path, double Start, double Tempo);
