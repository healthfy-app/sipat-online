namespace SipatOnline.Learning.Application.Draws;

/// <summary>One thing that happened in a round, in order: a winner, an absent winner, or a round skipped.</summary>
public sealed record DrawPick(int Order, int Round, Guid? PersonId, DrawPickKind Kind, DateTimeOffset At);
