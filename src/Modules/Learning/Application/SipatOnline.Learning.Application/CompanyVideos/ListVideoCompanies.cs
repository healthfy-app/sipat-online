using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>The private videos of the library, and the companies of each.</summary>
public sealed class ListVideoCompanies(CatalogAccess access, IVideoCompanyStore videos) : IUseCase<ListVideoCompaniesQuery, IReadOnlyList<VideoCompanies>>
{
    public async Task<Result<IReadOnlyList<VideoCompanies>>> HandleAsync(ListVideoCompaniesQuery query, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        return Result<IReadOnlyList<VideoCompanies>>.Success(await videos.ListAsync(cancellationToken));
    }
}
