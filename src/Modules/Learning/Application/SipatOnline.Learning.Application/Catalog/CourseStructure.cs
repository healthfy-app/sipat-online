using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>What a training holds: its videos in order, or its lessons with their videos.</summary>
public sealed class CourseStructure(
    CatalogAccess access,
    ICourseReads courses,
    ICourseContentStore contents,
    IVideoLibraryReads library,
    IApplicationUnitOfWork unitOfWork)
{
    public const int MaximumLessons = 100;
    private const int MaximumTitleLength = 200;
    private const int MaximumDescriptionLength = 2000;

    public async Task<Result<PlatformCourse>> SetVideosAsync(
        Guid courseId,
        IReadOnlyList<Guid>? videoIds,
        CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess)
        {
            return Result<PlatformCourse>.Failure(permission.Error);
        }

        if (videoIds is null || videoIds.Count != videoIds.Distinct().Count())
        {
            return CatalogErrors.VideosRepeated;
        }

        var course = await courses.FindAsync(courseId, cancellationToken);
        if (course is null)
        {
            return CatalogErrors.CourseNotFound;
        }

        if (videoIds.Count == 0 && course.Status == PlatformCourseStatus.Published)
        {
            return CatalogErrors.PublishedRequiresVideo;
        }

        var unready = await RefuseUnreadyNewVideosAsync(course, videoIds, cancellationToken);
        if (unready is not null)
        {
            return unready;
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (!await contents.SetVideosAsync(courseId, videoIds, cancellationToken))
        {
            return CatalogErrors.ListedVideoNotFound;
        }

        await access.WriteAsync("learning.platform_course.videos_changed", "platform_course", courseId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        var refreshed = await courses.FindAsync(courseId, cancellationToken);
        return refreshed is null
            ? CatalogErrors.CourseNotFound
            : Result<PlatformCourse>.Success(refreshed);
    }

    public async Task<Result<PlatformCourse>> SetStructureAsync(
        Guid courseId,
        IReadOnlyList<CourseLessonDraft>? lessons,
        CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.TrainingGrid, courseId);
        if (!permission.IsSuccess)
        {
            return Result<PlatformCourse>.Failure(permission.Error);
        }

        var normalized = Normalize(lessons);
        if (!normalized.IsSuccess)
        {
            return Result<PlatformCourse>.Failure(normalized.Error);
        }

        var allVideoIds = normalized.Value.SelectMany(item => item.Videos).Select(item => item.VideoId).ToArray();
        if (allVideoIds.Length != allVideoIds.Distinct().Count())
        {
            return CatalogErrors.VideosRepeated;
        }

        var course = await courses.FindAsync(courseId, cancellationToken);
        if (course is null)
        {
            return CatalogErrors.CourseNotFound;
        }

        if (allVideoIds.Length == 0 && course.Status == PlatformCourseStatus.Published)
        {
            return CatalogErrors.PublishedRequiresVideo;
        }

        var unready = await RefuseUnreadyNewVideosAsync(course, allVideoIds, cancellationToken);
        if (unready is not null)
        {
            return unready;
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (!await contents.SetStructureAsync(courseId, normalized.Value, cancellationToken))
        {
            return CatalogErrors.ListedVideoNotFound;
        }

        await access.WriteAsync("learning.platform_course.structure_changed", "platform_course", courseId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        var refreshed = await courses.FindAsync(courseId, cancellationToken);
        return refreshed is null
            ? CatalogErrors.CourseNotFound
            : Result<PlatformCourse>.Success(refreshed);
    }

    /// <summary>The lessons trimmed, each one with a title and its videos' titles within their limits.</summary>
    private static Result<IReadOnlyList<CourseLessonDraft>> Normalize(IReadOnlyList<CourseLessonDraft>? lessons)
    {
        if (lessons is null || lessons.Count > MaximumLessons)
        {
            return CatalogErrors.LessonsInvalid;
        }

        var normalized = new List<CourseLessonDraft>(lessons.Count);
        foreach (var lesson in lessons)
        {
            var title = lesson.Title?.Trim();
            var description = string.IsNullOrWhiteSpace(lesson.Description) ? null : lesson.Description.Trim();
            if (string.IsNullOrWhiteSpace(title) || title.Length > MaximumTitleLength
                || description?.Length > MaximumDescriptionLength || lesson.Videos is null)
            {
                return CatalogErrors.LessonInvalid;
            }

            var videos = new List<CourseLessonVideoDraft>(lesson.Videos.Count);
            foreach (var video in lesson.Videos)
            {
                var titleOverride = string.IsNullOrWhiteSpace(video.TitleOverride) ? null : video.TitleOverride.Trim();
                if (titleOverride?.Length > MaximumTitleLength)
                {
                    return CatalogErrors.LessonVideoTitleInvalid;
                }

                videos.Add(new CourseLessonVideoDraft(video.VideoId, titleOverride));
            }

            normalized.Add(new CourseLessonDraft(lesson.Id, title, description, videos));
        }

        return Result<IReadOnlyList<CourseLessonDraft>>.Success(normalized);
    }

    /// <summary>
    /// A video that is not in the course yet must be ready to be added. A video still converting that
    /// was uploaded straight into this course is already linked, so saving the course keeps it.
    /// </summary>
    private async Task<DomainError?> RefuseUnreadyNewVideosAsync(
        PlatformCourse course,
        IReadOnlyCollection<Guid> requestedIds,
        CancellationToken cancellationToken)
    {
        var linked = course.Videos.Select(video => video.Id).ToHashSet();
        var found = (await library.FindManyAsync(requestedIds.Where(id => !linked.Contains(id)).ToHashSet(), cancellationToken)).ToDictionary(video => video.Id);
        foreach (var videoId in requestedIds.Where(id => !linked.Contains(id)))
        {
            if (found.GetValueOrDefault(videoId) is { } video && video.Status != PlatformVideoStatus.Ready)
            {
                return CatalogErrors.VideoNotReady(video.Title);
            }
        }

        return null;
    }
}
