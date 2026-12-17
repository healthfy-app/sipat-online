namespace SipatOnline.Learning.Application.Draws;

/// <summary>A published training of the company, the draw of its end.</summary>
public sealed record DrawTraining(Guid Id, string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt);
