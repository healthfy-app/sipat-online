namespace SipatOnline.Learning.Application.Distribution;

/// <summary>A lesson of a day the company already has: what it plays, whether it is an extra, and its place.</summary>
public sealed record PublishedLesson(Guid Id, string Reference, bool IsBonus, int Position);
