using SipatOnline.Tenancy.Application.Finance;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>The companies and the site's orders as given. It hands every order over, so the tests see who leaves the unpaid ones out.</summary>
internal sealed class FakeFinanceQueries(IEnumerable<FinanceCompany> companies) : IFinanceQueries
{
    private readonly List<FinanceCompany> companies = [.. companies];

    public List<SiteOrder> Orders { get; } = [];

    public Task<IReadOnlyList<FinanceCompany>> CompaniesAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<FinanceCompany>>(companies);

    public Task<FinanceCompany?> CompanyAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(companies.SingleOrDefault(company => company.Id == id));

    public Task<IReadOnlyList<SiteOrder>> PaidSiteOrdersAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<SiteOrder>>(Orders);
}
