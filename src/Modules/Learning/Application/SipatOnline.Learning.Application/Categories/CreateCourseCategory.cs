using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Categories;

/// <summary>Makes a category. A name already there, whatever its case, gives back that one instead of a twin.</summary>
public sealed class CreateCourseCategory(CatalogAccess access, ICategoryStore categories, AuditedChange changes)
    : IUseCase<CreateCourseCategoryCommand, KeptCategory>
{
    public async Task<Result<KeptCategory>> HandleAsync(CreateCourseCategoryCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        if (CategoryName.Of(command.Name) is not { } name) return CategoryErrors.NameRequired;

        if (await categories.FindNamedAsync(name, null, cancellationToken) is { } there)
            return Result<KeptCategory>.Success(new KeptCategory(there, IsNew: false));
        var category = new CourseCategory(Guid.NewGuid(), name);
        return await changes.RunAsync(
            async token =>
            {
                await categories.AddAsync(category, access.Now, token);
                return Result<KeptCategory>.Success(new KeptCategory(category, IsNew: true));
            },
            _ => access.Line("learning.course_category.created", "course_category", category.Id),
            cancellationToken);
    }
}
