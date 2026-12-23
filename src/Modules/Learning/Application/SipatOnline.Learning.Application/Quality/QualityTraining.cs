namespace SipatOnline.Learning.Application.Quality;

/// <summary>A training of the company and whether anything was played in it.</summary>
public sealed record QualityTraining(Guid Id, string Title, DateTimeOffset StartsAt, bool HasSessions);
