using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>The companies whose look the portal can paint.</summary>
internal sealed class FakeCompanyBrandingQueries(params CompanyBrandingView[] companies) : ICompanyBrandingQueries
{
    public Task<CompanyBrandingView?> FindAsync(TenantId companyId, CancellationToken cancellationToken) =>
        Task.FromResult(companies.FirstOrDefault(company => company.Id == companyId.Value));
}
