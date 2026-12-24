using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>Every company with how many people it has, the ones with most collaborators first.</summary>
public sealed class ListPlatformCompanies(PlatformOperatorCheck operation, IPlatformCompanyQueries companies)
    : IUseCase<ListPlatformCompaniesQuery, IReadOnlyList<PlatformCompanyOverview>>
{
    public async Task<Result<IReadOnlyList<PlatformCompanyOverview>>> HandleAsync(ListPlatformCompaniesQuery query, CancellationToken cancellationToken) =>
        operation.Allowed
            ? Result<IReadOnlyList<PlatformCompanyOverview>>.Success(await companies.ByEmployeeCountAsync(cancellationToken))
            : Result<IReadOnlyList<PlatformCompanyOverview>>.Failure(PlatformDirectoryErrors.CannotSeeCompanies);
}
