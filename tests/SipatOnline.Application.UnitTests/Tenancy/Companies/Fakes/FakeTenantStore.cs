using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Application.UnitTests.Tenancy.Companies.Fakes;

/// <summary>The companies there are. Adding one is noted in the journal, and refused when a refusal is set.</summary>
internal sealed class FakeTenantStore(List<string> journal, params Tenant[] tenants) : ITenantStore
{
    public List<Tenant> Tenants { get; } = [.. tenants];

    public DomainError? Refusal { get; init; }

    public Task<Tenant?> FindAsync(TenantId tenantId, CancellationToken cancellationToken) =>
        Task.FromResult(Tenants.FirstOrDefault(tenant => tenant.Id == tenantId));

    public Task<Tenant?> FindByKeyAsync(TenantKey tenantKey, CancellationToken cancellationToken) =>
        Task.FromResult(Tenants.FirstOrDefault(tenant => tenant.Key == tenantKey));

    public Task<IReadOnlyList<Tenant>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Tenant>>(Tenants);

    public Task<Result<Tenant>> AddAsync(Tenant tenant, CancellationToken cancellationToken)
    {
        journal.Add("add");
        if (Refusal is { } refusal) return Task.FromResult(Result<Tenant>.Failure(refusal));
        Tenants.Add(tenant);
        return Task.FromResult(Result<Tenant>.Success(tenant));
    }

    public Task SaveAsync(Tenant tenant, CancellationToken cancellationToken) =>
        throw new NotSupportedException("Listing and creating companies never save one that exists.");
}
