using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>The history of the last open days, in the order they were moved.</summary>
internal sealed class FakeAccessHistory : ICompanyRenewalHistory
{
    public List<AccessChange> Changes { get; } = [];

    public Task AddAsync(AccessChange change, CancellationToken cancellationToken)
    {
        Changes.Add(change);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<CompanyRenewal>> SiteRenewalsAsync(Guid companyId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CompanyRenewal>>([]);

    public Task<IReadOnlyList<AccessChange>> ChangesAsync(Guid companyId, bool reopeningsOnly, int take, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<AccessChange>>(
            [.. Changes.Where(change => change.CompanyId == companyId && (change.IsReopening || !reopeningsOnly)).Reverse().Take(take)]);
}
