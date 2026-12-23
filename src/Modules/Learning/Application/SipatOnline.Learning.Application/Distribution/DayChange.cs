namespace SipatOnline.Learning.Application.Distribution;

/// <summary>What changes in a day the company already has, worked out before anything is written.</summary>
/// <param name="Lessons">Null when the videos are the same: their lessons stay as they are.</param>
/// <param name="Answers">Where the answers to a game go, by the game's id in the day: they follow it to its new place.</param>
public sealed record DayChange(LessonsChange? Lessons, IReadOnlyList<(string From, string To)> Answers);
