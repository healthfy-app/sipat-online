using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Categories;

/// <summary>Gives a category another name, which no other has.</summary>
public sealed class RenameCourseCategory(CatalogAccess access, ICategoryStore categories, AuditedChange changes)
    : IUseCase<RenameCourseCategoryCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RenameCourseCategoryCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        if (CategoryName.Of(command.Name) is not { } name) return CategoryErrors.NameRequired;
        return await changes.RunAsync(
            token => RenameAsync(new CourseCategory(command.CategoryId, name), token),
            _ => access.Line("learning.course_category.renamed", "course_category", command.CategoryId),
            cancellationToken);
    }

    private async Task<Result<Done>> RenameAsync(CourseCategory category, CancellationToken cancellationToken)
    {
        if (!await categories.ExistsAsync(category.Id, cancellationToken)) return CategoryErrors.NotFound;
        if (await categories.HoldNamedAsync(category.Name, category.Id, cancellationToken) is not null) return CategoryErrors.NameTaken;
        return await categories.RenameAsync(category, cancellationToken) ? Done.Success : CategoryErrors.NotFound;
    }
}
