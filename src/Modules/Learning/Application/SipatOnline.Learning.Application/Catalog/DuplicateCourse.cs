using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>Copies a model with everything it holds. The copy is a draft, and says in its name that it is one.</summary>
public sealed class DuplicateCourse(CatalogAccess access, ICourseReads courses, CourseCopying copying, AuditedChange changes)
    : IUseCase<DuplicateCourseCommand, PlatformCourse>
{
    public async Task<Result<PlatformCourse>> HandleAsync(DuplicateCourseCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        if (await courses.FindAsync(command.CourseId, cancellationToken) is not { } source) return CatalogErrors.CourseNotFound;
        if (!source.IsOfTheOperation) return CatalogErrors.OnlyAModelIsCopied;

        var copy = source with
        {
            Id = Guid.NewGuid(),
            Title = CourseTitle.OfCopy(source.Title),
            CreatedAt = access.Now,
            Status = PlatformCourseStatus.Draft
        };
        var copied = await changes.RunAsync(
            async token =>
            {
                await copying.CopyAsync(source, copy, token);
                return Done.Success;
            },
            _ => access.Line("learning.platform_course.duplicated", "platform_course", copy.Id),
            cancellationToken);
        if (!copied.IsSuccess) return copied.Error;
        return Result<PlatformCourse>.Success(await courses.FindAsync(copy.Id, cancellationToken) ?? copy);
    }
}
