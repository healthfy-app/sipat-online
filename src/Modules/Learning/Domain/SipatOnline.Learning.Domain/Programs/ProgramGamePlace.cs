namespace SipatOnline.Learning.Domain.Programs;

/// <summary>A game of a day and when the participant gets it: after how many of the day's videos (0: before the first).</summary>
public sealed record ProgramGamePlace(Guid GameId, int AfterVideo);
