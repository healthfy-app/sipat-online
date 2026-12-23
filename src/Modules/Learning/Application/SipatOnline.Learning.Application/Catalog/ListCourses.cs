using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>Every training of the catalog, the companies' too, by name.</summary>
public sealed class ListCourses(CatalogAccess access, ICourseReads courses) : IUseCase<ListCoursesQuery, IReadOnlyList<PlatformCourse>>
{
    public async Task<Result<IReadOnlyList<PlatformCourse>>> HandleAsync(ListCoursesQuery query, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        return Result<IReadOnlyList<PlatformCourse>>.Success(await courses.ListAsync(cancellationToken));
    }
}
