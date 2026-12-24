using SipatOnline.Learning.Application.Participation;

namespace SipatOnline.Learning.Endpoints.Participation;

/// <summary>The participant's home: every day assigned, and each one with its videos and the progress in them.</summary>
public sealed record LearningHomeResponse(IReadOnlyList<LearningTrackCard> Tracks, IReadOnlyList<LearningExperience> Experiences);
