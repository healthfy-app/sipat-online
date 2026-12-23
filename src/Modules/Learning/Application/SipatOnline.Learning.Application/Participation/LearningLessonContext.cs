namespace SipatOnline.Learning.Application.Participation;

/// <summary>A video of a day of the participant, with what is needed to play it and to keep what they watch.</summary>
public sealed record LearningLessonContext(
    Guid TrackId,
    Guid RevisionId,
    Guid LessonId,
    string ProviderAssetReference,
    long DurationMilliseconds,
    bool IsBonus = false,
    DateOnly? OpensOn = null,
    // when the training of the day ends; null when the day has no training to end
    DateTimeOffset? EndsAt = null);
