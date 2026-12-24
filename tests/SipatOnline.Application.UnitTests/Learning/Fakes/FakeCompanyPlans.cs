using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain.Plans;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The plan of the one company of the test.</summary>
internal sealed class FakeCompanyPlans(CompanyPlan plan) : ICompanyPlans
{
    public Task<CompanyPlan> GetAsync(Guid tenantId, CancellationToken cancellationToken) => Task.FromResult(plan);

    public Task<CompanyPlan> CurrentAsync(CancellationToken cancellationToken) => Task.FromResult(plan);

    public Task<CompanyCapabilities> CapabilitiesAsync(CancellationToken cancellationToken) => Task.FromResult(CompanyCapabilities.For(plan));
}
