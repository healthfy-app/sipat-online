using SipatOnline.BuildingBlocks.Domain.Plans;

namespace SipatOnline.BuildingBlocks.Application.Plans;

/// <summary>Reads the plan of a company. A company with no plan written down is on the smallest one.</summary>
public interface ICompanyPlans
{
    Task<CompanyPlan> GetAsync(Guid tenantId, CancellationToken cancellationToken);

    /// <summary>The plan of the company of the request: the administrator's, or the one the operator is working in.</summary>
    Task<CompanyPlan> CurrentAsync(CancellationToken cancellationToken);

    /// <summary>What the plan of the company of the request allows.</summary>
    Task<CompanyCapabilities> CapabilitiesAsync(CancellationToken cancellationToken);
}
