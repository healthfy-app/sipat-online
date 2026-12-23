using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Categories;

/// <summary>The categories, and how many trainings are in each.</summary>
public sealed class ListCourseCategories(CatalogAccess access, ICategoryStore categories)
    : IUseCase<ListCourseCategoriesQuery, IReadOnlyList<CountedCategory>>
{
    public async Task<Result<IReadOnlyList<CountedCategory>>> HandleAsync(ListCourseCategoriesQuery query, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        var counts = await categories.CourseCountsAsync(cancellationToken);
        return Result<IReadOnlyList<CountedCategory>>.Success(
            [.. (await categories.ListAsync(cancellationToken)).Select(category => new CountedCategory(category, counts.GetValueOrDefault(category.Id)))]);
    }
}
