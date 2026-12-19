using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.BuildingBlocks.Application.Plans;

/// <summary>Reads a company's time of use. A company with no date written down has no term.</summary>
public interface ICompanyAccessReader
{
    Task<CompanyAccess> GetAsync(Guid tenantId, CancellationToken cancellationToken);

    /// <summary>The time of use of the company of the request; with no company, no term.</summary>
    Task<CompanyAccess> CurrentAsync(CancellationToken cancellationToken);

    /// <summary>The company's name as its people know it, for the message of a closed company; read only when one is refused.</summary>
    Task<string> NameAsync(Guid tenantId, CancellationToken cancellationToken);
}
