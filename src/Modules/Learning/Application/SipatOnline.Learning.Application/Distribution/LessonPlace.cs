using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>A place of the day: the lesson that stays, now in it (null: a new one), and what is written in it.</summary>
/// <param name="Written">
/// Null when the lesson only takes its place: what was watched was measured against the length it has, so only an extra,
/// never measured, takes what the course has now.
/// </param>
public sealed record LessonPlace(Guid? StaysId, LearningLesson? Written);
