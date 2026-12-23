using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>A day as the company has it: its published revision, the lessons in it, in order, and the content frozen with them.</summary>
/// <param name="Content">Null when what was kept cannot be read: such a day is not changed around what people did in it.</param>
/// <param name="HoldsContent">What is frozen is, word for word, what would be frozen now.</param>
public sealed record PublishedDay(
    Guid TrackId, Guid RevisionId, IReadOnlyList<PublishedLesson> Lessons, LearningContentSnapshot? Content, bool HoldsContent)
{
    /// <summary>What each lesson plays, in order: how the lessons of a day are told apart.</summary>
    public IReadOnlyList<string> References => [.. Lessons.Select(lesson => lesson.Reference)];

    /// <summary>The very same videos, in the same order, each counting (or not) as it did.</summary>
    public bool HasVideosOf(DayContent next) =>
        Lessons.Select(lesson => (lesson.Reference, lesson.IsBonus))
            .SequenceEqual(next.Course.Videos.Select(video => (LessonReference.For(video), CourseSnapshots.IsBonus(video))));

    /// <summary>Nothing changed since the day was delivered.</summary>
    public bool IsAs(DayContent next) => HoldsContent && HasVideosOf(next);
}
