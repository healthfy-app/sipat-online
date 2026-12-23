using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>A change to a training of the catalog with its audit line, together or not at all, and then the training as it became.</summary>
public sealed class CourseChanges(CatalogAccess access, ICourseReads courses, AuditedChange changes)
{
    /// <param name="action">What the history says was done.</param>
    /// <param name="change">False when something it needs is not there: <paramref name="missing"/>.</param>
    public async Task<Result<PlatformCourse>> RunAsync(
        Guid courseId, string action, Func<CancellationToken, Task<bool>> change, DomainError missing, CancellationToken cancellationToken)
    {
        var changed = await changes.RunAsync(
            async token => await change(token) ? Done.Success : missing,
            _ => access.Line(action, "platform_course", courseId),
            cancellationToken);
        if (!changed.IsSuccess) return changed.Error;
        return await courses.FindAsync(courseId, cancellationToken) is { } course
            ? Result<PlatformCourse>.Success(course)
            : CatalogErrors.CourseNotFound;
    }
}
