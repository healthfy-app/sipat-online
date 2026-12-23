using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Categories;

/// <summary>Deletes a category. Its trainings stay, in none.</summary>
public sealed class DeleteCourseCategory(CatalogAccess access, ICategoryStore categories, AuditedChange changes)
    : IUseCase<DeleteCourseCategoryCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(DeleteCourseCategoryCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        return await changes.RunAsync(
            async token => await categories.DeleteAsync(command.CategoryId, token) ? Done.Success : CategoryErrors.NotFound,
            _ => access.Line("learning.course_category.deleted", "course_category", command.CategoryId),
            cancellationToken);
    }
}
