namespace SipatOnline.Learning.Application.Participation;

/// <summary>A video of a day of the participant, found and open to them.</summary>
public sealed record AssignedLesson(LearningParticipant Participant, LearningLessonContext Lesson);
