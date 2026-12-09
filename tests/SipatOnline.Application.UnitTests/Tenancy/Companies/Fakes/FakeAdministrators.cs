using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.Application.UnitTests.Tenancy.Companies.Fakes;

/// <summary>Gives a new company its first administrator, or refuses when a refusal is set. Noted as "admin" in the journal.</summary>
internal sealed class FakeAdministrators(List<string> journal) : IInitialClientAdminProvisioner
{
    public DomainError? Refusal { get; init; }

    public List<(TenantId Company, string? Login, string? Name, string? Password)> Calls { get; } = [];

    public Task<Result<Guid>> ProvisionAsync(TenantId tenantId, string? loginIdentifier, string? displayName, string? initialPassword,
        CancellationToken cancellationToken)
    {
        journal.Add("admin");
        Calls.Add((tenantId, loginIdentifier, displayName, initialPassword));
        return Task.FromResult(Refusal is { } refusal ? Result<Guid>.Failure(refusal) : Result<Guid>.Success(Guid.NewGuid()));
    }
}
