using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Appearance;

namespace SipatOnline.Tenancy.Application.Appearance;

/// <summary>The entry banner of a company, for whoever may see it.</summary>
public sealed class GetCompanyBanner(ITenantContext tenantContext, ICompanyImages images) : IUseCase<GetCompanyBannerQuery, CompanyImage>
{
    public async Task<Result<CompanyImage>> HandleAsync(GetCompanyBannerQuery query, CancellationToken cancellationToken) =>
        await images.FindBannerAsync(query.CompanyKey, cancellationToken) is { } banner && banner.IsSeenFrom(tenantContext.CurrentTenantId)
            ? Result<CompanyImage>.Success(banner)
            : Result<CompanyImage>.Failure(TenancyErrors.ImageNotFound);
}
