namespace SipatOnline.Learning.Domain.Participation;

/// <summary>The picture of a day's training, as the company's "Conteúdos" shows it now.</summary>
/// <param name="CourseId">The training of the catalog that has it.</param>
/// <param name="ChangedAt">When it last changed: when it does, so does its address.</param>
public sealed record DayCover(Guid CourseId, DateTimeOffset? ChangedAt);
