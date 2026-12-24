namespace SipatOnline.Learning.Application.Programs;

/// <summary>What the history says was done to a training.</summary>
/// <param name="Detail">What changed, in a few words; null when the act says it all.</param>
public sealed record ProgramAct(string Action, string? Detail = null);
