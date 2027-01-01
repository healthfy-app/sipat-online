using SipatOnline.Tenancy.Application.Partners;
using SipatOnline.Tenancy.Application.Partners.Managers;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>One partner that asked on the site, managed by who asked, who signs in with their e-mail; or none.</summary>
internal sealed class FakePartnerQueries(PartnerApplicant? partner) : IPartnerQueries
{
    public Task<string?> NameAsync(Guid partnerId, CancellationToken cancellationToken) => Task.FromResult(partner?.Name);

    public Task<PartnerApplicant?> FindAsync(Guid partnerId, CancellationToken cancellationToken) => Task.FromResult(partner);

    public Task<bool> HasDemoAsync(Guid partnerId, CancellationToken cancellationToken) => Task.FromResult(false);

    public Task<IReadOnlyList<PartnerCompanyCard>> CompaniesAsync(Guid partnerId, DateTimeOffset now, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PartnerCompanyCard>>([]);

    public Task<IReadOnlyList<PartnerOverview>> ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<PartnerOverview>>([]);

    public Task<IReadOnlyList<PartnerManagerContact>?> ManagersAsync(Guid partnerId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PartnerManagerContact>?>(partner is null ? null : [new(partner.ManagerName, partner.ManagerEmail, partner.ManagerEmail)]);
}
