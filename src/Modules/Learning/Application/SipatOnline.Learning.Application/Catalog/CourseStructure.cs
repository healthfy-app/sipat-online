using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using static SipatOnline.Learning.Application.Catalog.CatalogErrors;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>What a training holds: its videos in order, or its lessons with their videos.</summary>
public sealed class CourseStructure(
    CatalogAccess access,
    IPlatformCourseCatalogStore catalogStore,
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
            return Failure<PlatformCourse>(
                "learning.platform_course.videos_invalid",
                "Informe cada vídeo no máximo uma vez.");
        }

        var course = await catalogStore.FindCourseAsync(courseId, cancellationToken);
        if (course is null)
        {
            return CourseNotFound<PlatformCourse>();
        }

        if (videoIds.Count == 0 && course.Status == PlatformCourseStatus.Published)
        {
            return Failure<PlatformCourse>(
                "learning.platform_course.publish_requires_video",
                "Um curso publicado precisa ter ao menos um vídeo.");
        }

        var unready = await RefuseUnreadyNewVideosAsync(course, videoIds, cancellationToken);
        if (unready is not null)
        {
            return unready;
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (!await catalogStore.SetCourseVideosAsync(courseId, videoIds, cancellationToken))
        {
            return Failure<PlatformCourse>(
                "learning.platform_course.video_not_found",
                "Um dos vídeos informados não foi encontrado.");
        }

        await access.WriteAsync("learning.platform_course.videos_changed", "platform_course", courseId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        var refreshed = await catalogStore.FindCourseAsync(courseId, cancellationToken);
        return refreshed is null
            ? CourseNotFound<PlatformCourse>()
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
            return Failure<PlatformCourse>(
                "learning.platform_course.videos_invalid",
                "Informe cada vídeo no máximo uma vez.");
        }

        var course = await catalogStore.FindCourseAsync(courseId, cancellationToken);
        if (course is null)
        {
            return CourseNotFound<PlatformCourse>();
        }

        if (allVideoIds.Length == 0 && course.Status == PlatformCourseStatus.Published)
        {
            return Failure<PlatformCourse>(
                "learning.platform_course.publish_requires_video",
                "Um curso publicado precisa ter ao menos um vídeo.");
        }

        var unready = await RefuseUnreadyNewVideosAsync(course, allVideoIds, cancellationToken);
        if (unready is not null)
        {
            return unready;
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (!await catalogStore.SetCourseStructureAsync(courseId, normalized.Value, cancellationToken))
        {
            return Failure<PlatformCourse>(
                "learning.platform_course.video_not_found",
                "Um dos vídeos informados não foi encontrado.");
        }

        await access.WriteAsync("learning.platform_course.structure_changed", "platform_course", courseId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        var refreshed = await catalogStore.FindCourseAsync(courseId, cancellationToken);
        return refreshed is null
            ? CourseNotFound<PlatformCourse>()
            : Result<PlatformCourse>.Success(refreshed);
    }

    /// <summary>The lessons trimmed, each one with a title and its videos' titles within their limits.</summary>
    private static Result<IReadOnlyList<CourseLessonDraft>> Normalize(IReadOnlyList<CourseLessonDraft>? lessons)
    {
        if (lessons is null || lessons.Count > MaximumLessons)
        {
            return Failure<IReadOnlyList<CourseLessonDraft>>(
                "learning.platform_course.lessons_invalid",
                "Informe de 0 a 100 aulas.");
        }

        var normalized = new List<CourseLessonDraft>(lessons.Count);
        foreach (var lesson in lessons)
        {
            var title = lesson.Title?.Trim();
            var description = string.IsNullOrWhiteSpace(lesson.Description) ? null : lesson.Description.Trim();
            if (string.IsNullOrWhiteSpace(title) || title.Length > MaximumTitleLength
                || description?.Length > MaximumDescriptionLength || lesson.Videos is null)
            {
                return Failure<IReadOnlyList<CourseLessonDraft>>(
                    "learning.platform_course.lesson_invalid",
                    "Cada aula precisa de um título de até 200 caracteres.");
            }

            var videos = new List<CourseLessonVideoDraft>(lesson.Videos.Count);
            foreach (var video in lesson.Videos)
            {
                var titleOverride = string.IsNullOrWhiteSpace(video.TitleOverride) ? null : video.TitleOverride.Trim();
                if (titleOverride?.Length > MaximumTitleLength)
                {
                    return Failure<IReadOnlyList<CourseLessonDraft>>(
                        "learning.platform_course.video_title_invalid",
                        "O título do vídeo pode ter até 200 caracteres.");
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
    private async Task<Result<PlatformCourse>?> RefuseUnreadyNewVideosAsync(
        PlatformCourse course,
        IReadOnlyCollection<Guid> requestedIds,
        CancellationToken cancellationToken)
    {
        var linked = course.Videos.Select(video => video.Id).ToHashSet();
        var found = (await catalogStore.FindVideosAsync(requestedIds.Where(id => !linked.Contains(id)).ToHashSet(), cancellationToken)).ToDictionary(video => video.Id);
        foreach (var videoId in requestedIds.Where(id => !linked.Contains(id)))
        {
            if (found.GetValueOrDefault(videoId) is { } video && video.Status != PlatformVideoStatus.Ready)
            {
                return Failure<PlatformCourse>(
                    "learning.platform_course.video_not_ready",
                    $"O vídeo \"{video.Title}\" ainda não está pronto e não pode entrar num curso.");
            }
        }

        return null;
    }
}
