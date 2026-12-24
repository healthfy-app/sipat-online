using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Partners;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>The managers of the partners, noted as "manager" in the journal. The platform takes every password, or none.</summary>
internal sealed class FakePartnerManagers(List<string> journal) : IPartnerManagerProvisioner
{
    public bool Accepts { get; init; } = true;

    public Task<bool> AcceptsAsync(string? password) => Task.FromResult(Accepts);

    public Task<Result<Guid>> ProvisionAsync(TenantId partnerId, string? loginIdentifier, string? displayName, string? password, CancellationToken cancellationToken)
    {
        journal.Add("manager");
        return Task.FromResult(Result<Guid>.Success(Guid.NewGuid()));
    }
}
