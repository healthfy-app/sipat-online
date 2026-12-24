using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Appearance;

namespace SipatOnline.Tenancy.Application.Appearance;

/// <summary>The logo of a company, for whoever may see it.</summary>
public sealed class GetCompanyLogo(ITenantContext tenantContext, ICompanyImages images) : IUseCase<GetCompanyLogoQuery, CompanyImage>
{
    public async Task<Result<CompanyImage>> HandleAsync(GetCompanyLogoQuery query, CancellationToken cancellationToken) =>
        await images.FindLogoAsync(query.CompanyKey, cancellationToken) is { } logo && logo.IsSeenFrom(tenantContext.CurrentTenantId)
            ? Result<CompanyImage>.Success(logo)
            : Result<CompanyImage>.Failure(TenancyErrors.ImageNotFound);
}
