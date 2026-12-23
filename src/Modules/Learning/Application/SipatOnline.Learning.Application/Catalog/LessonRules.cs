using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The lessons of a training as they are kept: each with a name, and its texts and its videos' names within their limits.</summary>
public static class LessonRules
{
    public const int MaximumLessons = 100;

    public static Result<IReadOnlyList<CourseLessonDraft>> Clean(IReadOnlyList<CourseLessonDraft>? lessons)
    {
        if (lessons is null || lessons.Count > MaximumLessons) return CatalogErrors.LessonsInvalid;
        var kept = new List<CourseLessonDraft>(lessons.Count);
        foreach (var lesson in lessons)
        {
            var clean = Clean(lesson);
            if (!clean.IsSuccess) return clean.Error;
            kept.Add(clean.Value);
        }

        return Result<IReadOnlyList<CourseLessonDraft>>.Success(kept);
    }

    private static Result<CourseLessonDraft> Clean(CourseLessonDraft lesson)
    {
        var description = CourseDescription.Of(lesson.Description);
        if (CourseTitle.Of(lesson.Title) is not { } title || !CourseDescription.Fits(description) || lesson.Videos is null)
            return CatalogErrors.LessonInvalid;

        var videos = lesson.Videos.Select(video => video with { TitleOverride = Name(video.TitleOverride) }).ToArray();
        return videos.Any(video => video.TitleOverride is { Length: > CourseTitle.MaximumLength })
            ? CatalogErrors.LessonVideoTitleInvalid
            : Result<CourseLessonDraft>.Success(new CourseLessonDraft(lesson.Id, title, description, videos));
    }

    /// <summary>The name a video has in this lesson alone; none keeps the one of the library.</summary>
    private static string? Name(string? title) => string.IsNullOrWhiteSpace(title) ? null : title.Trim();
}
