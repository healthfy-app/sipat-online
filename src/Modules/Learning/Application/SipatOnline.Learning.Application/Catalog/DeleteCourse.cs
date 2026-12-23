using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>
/// Deletes a model of the operation's. The companies that already received it keep their copy, and a company's training
/// leaves only with that training, from the company's own list.
/// </summary>
public sealed class DeleteCourse(CatalogAccess access, ICourseReads courses, ICourseStore store, AuditedChange changes) : IUseCase<DeleteCourseCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(DeleteCourseCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        if (await courses.FindAsync(command.CourseId, cancellationToken) is { TenantId: not null }) return CatalogErrors.OfACompany;

        return await changes.RunAsync(
            async token => await store.DeleteAsync(command.CourseId, token) ? Done.Success : CatalogErrors.CourseNotFound,
            _ => access.Line("learning.platform_course.deleted", "platform_course", command.CourseId),
            cancellationToken);
    }
}
