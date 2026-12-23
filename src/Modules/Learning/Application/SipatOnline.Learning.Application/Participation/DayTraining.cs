namespace SipatOnline.Learning.Application.Participation;

/// <summary>The training a day is of, as the participant's cards show it.</summary>
/// <param name="HasCover">It has a picture now, as the company's "Conteúdos" shows it.</param>
/// <param name="CoverUpdatedAt">When that picture last changed: when it does, so does its address.</param>
public sealed record DayTraining(
    string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string Status, bool HasCover, DateTimeOffset? CoverUpdatedAt);
