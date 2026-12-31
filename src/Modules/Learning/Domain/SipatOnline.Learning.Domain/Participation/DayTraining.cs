namespace SipatOnline.Learning.Domain.Participation;

/// <summary>The training a day is of, as the participant's cards show it.</summary>
/// <param name="Cover">Null when it has no picture.</param>
public sealed record DayTraining(string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string Status, DayCover? Cover);
