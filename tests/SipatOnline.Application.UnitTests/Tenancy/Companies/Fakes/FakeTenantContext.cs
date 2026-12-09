using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Application.UnitTests.Tenancy.Companies.Fakes;

/// <summary>The company of the request: none for the operation on its own address, one when the operator works inside it.</summary>
internal sealed class FakeTenantContext(Guid? company) : ITenantContext
{
    public TenantId? CurrentTenantId { get; } = company is { } id ? new TenantId(id) : null;
}
