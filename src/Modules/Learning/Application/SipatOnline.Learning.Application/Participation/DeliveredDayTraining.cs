namespace SipatOnline.Learning.Application.Participation;

/// <summary>The training a delivered day is of, and nothing of what the day brings.</summary>
/// <param name="EndsAt">When it ends; null when the day has no training any more.</param>
public sealed record DeliveredDayTraining(Guid SipatEventId, DateTimeOffset? EndsAt);
