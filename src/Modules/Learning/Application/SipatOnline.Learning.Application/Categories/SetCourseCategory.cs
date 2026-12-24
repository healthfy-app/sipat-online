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
        return await changes.RunAsync(
            async token =>
            {
                // held before the training goes in: one being deleted now either is gone, or takes this training out too
                if (command.CategoryId is { } category && !await categories.HoldAsync(category, token)) return CategoryErrors.Unknown;
                return await store.SetCategoryAsync(command.CourseId, command.CategoryId, token) ? Done.Success : CatalogErrors.CourseNotFound;
            },
            _ => access.Line("learning.platform_course.category_changed", "platform_course", command.CourseId),
            cancellationToken);
    }
}
