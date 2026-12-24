using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog.Covers;

/// <summary>Takes the picture off a training.</summary>
public sealed class RemoveCourseCover(CatalogAccess access, ICourseCoverStore covers, CourseChanges changes)
    : IUseCase<RemoveCourseCoverCommand, PlatformCourse>
{
    public async Task<Result<PlatformCourse>> HandleAsync(RemoveCourseCoverCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.TrainingDetails, command.CourseId);
        if (!permission.IsSuccess) return permission.Error;
        return await changes.RunAsync(command.CourseId, "learning.platform_course.cover_removed",
            async (course, token) => await covers.RemoveAsync(course.Id, token)
                ? Result<bool>.Success(course.CoverContentType is not null)
                : CatalogErrors.CourseNotFound, cancellationToken);
    }
}
