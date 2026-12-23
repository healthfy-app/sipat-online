using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Categories;

/// <summary>Puts a training in a category, or in none.</summary>
public sealed class SetCourseCategory(
    CatalogAccess access, ICourseReads courses, ICategoryStore categories, ICourseStore store, AuditedChange changes)
    : IUseCase<SetCourseCategoryCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(SetCourseCategoryCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        if (!await courses.ExistsAsync(command.CourseId, cancellationToken)) return CatalogErrors.CourseNotFound;
        if (command.CategoryId is { } category && !await categories.ExistsAsync(category, cancellationToken)) return CategoryErrors.Unknown;
        return await changes.RunAsync(
            async token => await store.SetCategoryAsync(command.CourseId, command.CategoryId, token) ? Done.Success : CatalogErrors.CourseNotFound,
            _ => access.Line("learning.platform_course.category_changed", "platform_course", command.CourseId),
            cancellationToken);
    }
}
