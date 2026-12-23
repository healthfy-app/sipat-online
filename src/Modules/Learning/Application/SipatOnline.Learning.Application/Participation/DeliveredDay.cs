namespace SipatOnline.Learning.Application.Participation;

/// <summary>
/// A day as it was delivered to a participant, read whole: its training, its videos in order and what they watched of each.
/// What the participant is told of it is made from here (<see cref="LearningExperience.Of"/>).
/// </summary>
/// <param name="HasCover">The training had a picture when the day was delivered, kept with it.</param>
/// <param name="Training">The training the day is of; null when the day has none any more.</param>
public sealed record DeliveredDay(
    Guid TrackId,
    Guid SipatEventId,
    string Title,
    string? Description,
    Guid RevisionId,
    int RevisionNumber,
    bool HasCover,
    DayPlace Place,
    DayTraining? Training,
    IReadOnlyList<DeliveredLesson> Lessons);
