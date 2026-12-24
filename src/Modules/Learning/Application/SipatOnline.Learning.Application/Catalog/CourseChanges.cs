using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>
/// A change to a training of the catalog with its audit line, together or not at all, and then the training as it became.
/// The training is held, and only then read: two people changing it go one after the other, and what decides whether a
/// change may be made is the training that the one before left.
/// </summary>
public sealed class CourseChanges(CatalogAccess access, ICourseReads courses, ITrainingGrids grids, AuditedChange changes)
{
    /// <summary>A change to what the training holds.</summary>
    /// <param name="refusal">Why the training, as it is now, may not hold that, or null.</param>
    public Task<Result<PlatformCourse>> OfGridAsync(
        Guid courseId, string action, Func<PlatformCourse, CancellationToken, Task<DomainError?>> refusal,
        Func<TrainingGrid, TrainingGrid> change, CancellationToken cancellationToken) =>
        RunAsync(courseId, action,
            async (course, token) =>
            {
                if (await refusal(course, token) is { } refused) return refused;
                await grids.ChangeAsync(courseId, change, token);
                return Done.Success;
            }, cancellationToken);

    /// <param name="action">What the history says was done.</param>
    /// <param name="change">Changes the training, given as it is now, or says why not.</param>
    public async Task<Result<PlatformCourse>> RunAsync(
        Guid courseId, string action, Func<PlatformCourse, CancellationToken, Task<Result<Done>>> change, CancellationToken cancellationToken)
    {
        var changed = await changes.RunAsync(
            async token =>
            {
                await grids.HoldAsync(courseId, token);
                return await courses.FindAsync(courseId, token) is { } held ? await change(held, token) : CatalogErrors.CourseNotFound;
            },
            _ => access.Line(action, "platform_course", courseId),
            cancellationToken);
        if (!changed.IsSuccess) return changed.Error;
        return await courses.FindAsync(courseId, cancellationToken) is { } course
            ? Result<PlatformCourse>.Success(course)
            : CatalogErrors.CourseNotFound;
    }
}
