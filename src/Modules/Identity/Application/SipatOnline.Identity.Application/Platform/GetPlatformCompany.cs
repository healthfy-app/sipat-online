using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>One company as the operation's list shows it, for the pages inside it.</summary>
public sealed class GetPlatformCompany(PlatformOperatorCheck operation, IPlatformCompanyQueries companies)
    : IUseCase<GetPlatformCompanyQuery, PlatformCompanyOverview>
{
    public async Task<Result<PlatformCompanyOverview>> HandleAsync(GetPlatformCompanyQuery query, CancellationToken cancellationToken)
    {
        if (!operation.Allowed) return PlatformDirectoryErrors.CannotSeeCompanies;
        return await companies.OverviewAsync(new TenantId(query.CompanyId), cancellationToken) is { } company
            ? Result<PlatformCompanyOverview>.Success(company)
            : PlatformDirectoryErrors.CompanyNotFound;
    }
}
