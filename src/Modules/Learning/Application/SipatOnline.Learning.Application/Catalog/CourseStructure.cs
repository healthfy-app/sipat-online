using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The lessons an editor sent, as the training holds them.</summary>
internal static class CourseStructure
{
    /// <summary>A lesson the training has stays the same one, with its day; one it does not know is new.</summary>
    public static TrainingGrid Over(TrainingGrid grid, IReadOnlyList<CourseLessonDraft> drafts)
    {
        var known = grid.Lessons.ToDictionary(lesson => lesson.Id);
        GridLesson[] lessons = [.. drafts.Select(draft => draft.Id is { } id && known.TryGetValue(id, out var lesson)
            ? lesson with { Title = draft.Title, Description = draft.Description }
            : new GridLesson(Guid.NewGuid(), draft.Title, draft.Description))];
        return grid.Holding(lessons, [.. drafts.Zip(lessons).SelectMany(pair =>
            pair.First.Videos.Select(video => new PlacedVideo(video.VideoId, pair.Second.Id, video.TitleOverride)))]);
    }
}
