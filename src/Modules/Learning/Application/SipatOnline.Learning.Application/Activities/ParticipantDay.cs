using SipatOnline.Learning.Domain.Activities;

namespace SipatOnline.Learning.Application.Activities;

/// <summary>A participant and the games of a day of theirs.</summary>
public sealed record ParticipantDay(LearningParticipant Participant, LearningActivities Activities);
