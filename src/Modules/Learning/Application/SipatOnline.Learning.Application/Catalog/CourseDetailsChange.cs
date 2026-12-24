using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>
/// Changes the details of a training's content and, in the same transaction, the name of the company's training that
/// carries it: one name, never one in each place.
/// </summary>
public sealed class CourseDetailsChange(ICourseStore store, ICourseTrainingTitles titles, CourseChanges changes)
{
    /// <param name="details">What it has from now on, given the training as the one before left it: what is not being changed stays.</param>
    public Task<Result<PlatformCourse>> RunAsync(Guid courseId, Func<PlatformCourse, CourseDetails> details, CancellationToken cancellationToken) =>
        changes.RunAsync(courseId, "learning.platform_course.updated",
            async (course, token) =>
            {
                var next = details(course);
                if (next.Status == PlatformCourseStatus.Published && course.Videos.Count == 0) return CatalogErrors.PublishRequiresVideo;
                await titles.FollowAsync(course.Id, next.Title, token);
                return await store.UpdateAsync(course.Id, next, token)
                    ? Result<bool>.Success(next != CourseDetails.Of(course))
                    : CatalogErrors.CourseNotFound;
            }, cancellationToken);
}
