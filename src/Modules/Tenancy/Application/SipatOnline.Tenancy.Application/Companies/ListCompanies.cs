using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>Every company there is, for the operation.</summary>
public sealed class ListCompanies(ICurrentActor actor, ITenantStore tenants) : IUseCase<ListCompaniesQuery, IReadOnlyList<TenantSummary>>
{
    public async Task<Result<IReadOnlyList<TenantSummary>>> HandleAsync(ListCompaniesQuery query, CancellationToken cancellationToken)
    {
        if (!actor.IsInRole(PlatformRoles.PlatformOperator)) return Result<IReadOnlyList<TenantSummary>>.Failure(TenancyErrors.ListForbidden);

        var companies = await tenants.ListAsync(cancellationToken);
        return Result<IReadOnlyList<TenantSummary>>.Success(companies.Select(TenantSummary.Of).ToArray());
    }
}
