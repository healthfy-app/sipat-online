namespace SipatOnline.Learning.Application.Programs;

/// <summary>What the participants did with a training: whether it delivered days, and whether anyone started them.</summary>
public sealed record ProgramUse(bool Delivered, bool Started);
