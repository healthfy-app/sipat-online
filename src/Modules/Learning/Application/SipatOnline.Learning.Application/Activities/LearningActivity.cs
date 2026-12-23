using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Activities;

/// <summary>
/// A game of a participant's day, and what they made of it. It opens after <paramref name="AfterVideoCount"/> videos, or in
/// the middle of one (<paramref name="LessonId"/>, at <paramref name="TimeMilliseconds"/>).
/// </summary>
public sealed record LearningActivity(string Id, GameModule Module, int AfterVideoCount,
    Guid? LessonId, long? TimeMilliseconds, string? Outcome);
