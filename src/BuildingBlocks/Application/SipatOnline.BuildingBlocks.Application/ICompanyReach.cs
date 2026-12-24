using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.BuildingBlocks.Application;

/// <summary>Reads how far whoever is asking reaches. One answer per request.</summary>
public interface ICompanyReach
{
    ValueTask<CompanyReach> CurrentAsync(CancellationToken cancellationToken);
}
