using SipatOnline.Tenancy.Application.Partners;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>One partner that asked on the site, or none.</summary>
internal sealed class FakePartnerQueries(PartnerApplicant? partner) : IPartnerQueries
{
    public Task<string?> NameAsync(Guid partnerId, CancellationToken cancellationToken) => Task.FromResult(partner?.Name);

    public Task<PartnerApplicant?> FindAsync(Guid partnerId, CancellationToken cancellationToken) => Task.FromResult(partner);

    public Task<bool> HasDemoAsync(Guid partnerId, CancellationToken cancellationToken) => Task.FromResult(false);

    public Task<IReadOnlyList<PartnerCompanyCard>> CompaniesAsync(Guid partnerId, DateTimeOffset now, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PartnerCompanyCard>>([]);

    public Task<IReadOnlyList<PartnerOverview>> ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<PartnerOverview>>([]);
}
