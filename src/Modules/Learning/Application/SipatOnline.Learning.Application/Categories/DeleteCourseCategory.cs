using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Categories;

/// <summary>Deletes a category. Its trainings stay, in none.</summary>
public sealed class DeleteCourseCategory(CatalogAccess access, ICategoryStore categories, AuditedChange changes)
    : IUseCase<DeleteCourseCategoryCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(DeleteCourseCategoryCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;

        var deleted = await changes.RunAsync(
            async token => await categories.DeleteAsync(command.CategoryId, token) is { } category
                ? Result<CourseCategory>.Success(category)
                : CategoryErrors.NotFound,
            // its name is only here from now on
            category => access.Line("learning.course_category.deleted", "course_category", category.Id, category.Name),
            cancellationToken);
        return deleted.AsDone();
    }
}
