using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The time of use of the one company of the test; open for ever when none is said.</summary>
internal sealed class FakeCompanyAccess(CompanyAccess? access = null) : ICompanyAccessReader
{
    private readonly CompanyAccess kept = access ?? CompanyAccess.Open;

    public Task<CompanyAccess> GetAsync(Guid tenantId, CancellationToken cancellationToken) => Task.FromResult(kept);

    public Task<CompanyAccess> CurrentAsync(CancellationToken cancellationToken) => Task.FromResult(kept);

    public Task<string> NameAsync(Guid tenantId, CancellationToken cancellationToken) => Task.FromResult("Empresa Cedro");
}
