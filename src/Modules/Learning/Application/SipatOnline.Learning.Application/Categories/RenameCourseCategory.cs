using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Categories;

/// <summary>Gives a category another name, which no other has.</summary>
public sealed class RenameCourseCategory(CatalogAccess access, ICategoryStore categories) : IUseCase<RenameCourseCategoryCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RenameCourseCategoryCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        if (CategoryName.Of(command.Name) is not { } name) return CategoryErrors.NameRequired;
        if (!await categories.ExistsAsync(command.CategoryId, cancellationToken)) return CategoryErrors.NotFound;
        if (await categories.FindNamedAsync(name, command.CategoryId, cancellationToken) is not null) return CategoryErrors.NameTaken;
        return await categories.RenameAsync(new CourseCategory(command.CategoryId, name), cancellationToken) ? Done.Success : CategoryErrors.NotFound;
    }
}
