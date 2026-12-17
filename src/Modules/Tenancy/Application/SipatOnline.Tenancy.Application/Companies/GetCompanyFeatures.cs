using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>Every switch of a company, for the operation only.</summary>
public sealed class GetCompanyFeatures(ICurrentActor actor, ITenantContext tenantContext, ICompanyFeatureQueries features)
    : IUseCase<CompanyFeaturesQuery, CompanyFeatures>
{
    public async Task<Result<CompanyFeatures>> HandleAsync(CompanyFeaturesQuery query, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return Result<CompanyFeatures>.Failure(TenancyErrors.FeaturesForbidden);
        return await features.FindAsync(query.CompanyId, cancellationToken) is { } found
            ? Result<CompanyFeatures>.Success(found)
            : Result<CompanyFeatures>.Failure(TenancyErrors.FeaturesNotFound);
    }
}
