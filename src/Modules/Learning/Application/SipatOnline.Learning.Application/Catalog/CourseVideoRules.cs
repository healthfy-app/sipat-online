using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>Whether a training may hold these videos.</summary>
public sealed class CourseVideoRules(ICourseReads courses, IVideoLibraryReads library)
{
    /// <summary>
    /// Why the training may not hold them, or null. One already published keeps at least one video, and a video that was not
    /// in it has to be ready. One still converting that was uploaded straight into this training is in it already, and stays.
    /// </summary>
    public async Task<DomainError?> RefuseAsync(Guid courseId, IReadOnlyList<Guid> videoIds, CancellationToken cancellationToken)
    {
        if (videoIds.Count != videoIds.Distinct().Count()) return CatalogErrors.VideosRepeated;
        if (await courses.FindAsync(courseId, cancellationToken) is not { } course) return CatalogErrors.CourseNotFound;
        if (videoIds.Count == 0 && course.Status == PlatformCourseStatus.Published) return CatalogErrors.PublishedRequiresVideo;

        var added = videoIds.Except(course.Videos.Select(video => video.Id)).ToArray();
        var found = (await library.FindManyAsync(added.ToHashSet(), cancellationToken)).ToDictionary(video => video.Id);
        var unready = added.Select(id => found.GetValueOrDefault(id)).FirstOrDefault(video => video is not null && video.Status != PlatformVideoStatus.Ready);
        if (unready is not null) return CatalogErrors.VideoNotReady(unready.Title);
        return found.Count == added.Length ? null : CatalogErrors.ListedVideoNotFound;
    }
}
