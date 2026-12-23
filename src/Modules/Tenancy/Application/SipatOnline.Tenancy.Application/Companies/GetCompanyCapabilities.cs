using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>What the plan of the company of the request gives it, and until when it is open.</summary>
public sealed class GetCompanyCapabilities(ICompanyPlans plans, ICompanyAccessReader companies, TimeProvider clock)
    : IUseCase<CompanyCapabilitiesQuery, CompanyCapabilitiesView>
{
    public async Task<Result<CompanyCapabilitiesView>> HandleAsync(CompanyCapabilitiesQuery query, CancellationToken cancellationToken)
    {
        var plan = await plans.CurrentAsync(cancellationToken);
        var access = await companies.CurrentAsync(cancellationToken);
        return Result<CompanyCapabilitiesView>.Success(
            CompanyCapabilitiesView.Of(plan, access.Until, access.IsClosed(Brasilia.Today(clock))));
    }
}
