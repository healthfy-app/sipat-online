using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Catalog.Covers;

/// <summary>The picture of any training of the catalog, for the operation.</summary>
public sealed class GetCourseCover(CatalogAccess access, ICourseCoverStore covers) : IUseCase<GetCourseCoverQuery, PlatformCourseCover>
{
    public async Task<Result<PlatformCourseCover>> HandleAsync(GetCourseCoverQuery query, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        return await covers.FindAsync(query.CourseId, cancellationToken) is { } cover
            ? Result<PlatformCourseCover>.Success(cover)
            : CatalogErrors.CoverNotFound;
    }
}
