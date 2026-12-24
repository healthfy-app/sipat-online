using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Endpoints.Games;
using SipatOnline.Learning.Endpoints.Videos;

namespace SipatOnline.Learning.Endpoints.Catalog;

/// <summary>A training of the catalog, with everything it holds.</summary>
public sealed record PlatformCourseResponse(
    Guid Id,
    string Title,
    string? Description,
    DateTimeOffset CreatedAt,
    string Status,
    bool GamificationEnabled,
    IReadOnlyList<PlatformCourseVideoResponse> Videos,
    string GameType,
    IReadOnlyList<CourseModulePlacementDto> Modules,
    string? CoverUrl,
    IReadOnlyList<PlatformCourseLessonDto>? Lessons = null,
    Guid? CategoryId = null,
    Guid? TenantId = null,
    bool IsReadySipat = false,
    bool OpensByDay = false)
{
    public static PlatformCourseResponse From(PlatformCourse course) => Of(course, "/api/platform/catalog");

    /// <summary>The same, with the picture where a company reads it.</summary>
    public static PlatformCourseResponse ForCompany(PlatformCourse course) => Of(course, "/api/admin/sipat-catalog");

    /// <summary>The answer of whoever changed it: the training as it became.</summary>
    internal static Ok<PlatformCourseResponse> Ok(PlatformCourse course) => TypedResults.Ok(From(course));

    private static PlatformCourseResponse Of(PlatformCourse course, string catalog) => new(
        course.Id,
        course.Title,
        course.Description,
        course.CreatedAt,
        course.Status.ToString(),
        course.GamificationEnabled,
        course.Videos.Select(PlatformCourseVideoResponse.From).ToArray(),
        course.GameType.ToString(),
        course.Modules.Select(CourseModulePlacementDto.From).ToArray(),
        course.CoverContentType is null
            ? null
            : $"{catalog}/courses/{course.Id:D}/cover?v={course.CoverUpdatedAt?.ToUnixTimeMilliseconds()}",
        (course.Lessons ?? []).Select(PlatformCourseLessonDto.From).ToArray(),
        course.CategoryId,
        course.TenantId,
        course.IsReadySipat,
        course.OpensByDay);
}
