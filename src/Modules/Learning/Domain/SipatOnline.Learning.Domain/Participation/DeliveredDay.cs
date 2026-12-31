using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Participation;

/// <summary>
/// A day as it was delivered, read whole: its training, its videos in order and what the participant it was read for watched
/// of each. What the participant is told of it is made from here (<c>LearningExperience.Of</c>).
/// </summary>
/// <param name="TenantId">The company it was delivered in.</param>
/// <param name="Training">The training the day is of; null when the day has none any more.</param>
public sealed record DeliveredDay(
    TenantId TenantId,
    Guid TrackId,
    Guid SipatEventId,
    string Title,
    string? Description,
    Guid RevisionId,
    int RevisionNumber,
    DayPlace Place,
    DayTraining? Training,
    IReadOnlyList<DeliveredLesson> Lessons);
