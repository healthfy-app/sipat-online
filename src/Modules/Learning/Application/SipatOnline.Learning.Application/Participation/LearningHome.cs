namespace SipatOnline.Learning.Application.Participation;

/// <summary>The participant's home in one answer: the days of every training, and each day with its videos.</summary>
public sealed record LearningHome(IReadOnlyList<LearningTrackCard> Tracks, IReadOnlyList<LearningExperience> Experiences);
