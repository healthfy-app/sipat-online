using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>A lesson ready to enter a day, with the course lesson ("Aula") it sits in, when the course has them.</summary>
public sealed record LessonDraft(LearningLesson Lesson, string? Section);
