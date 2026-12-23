using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Conversion;

/// <summary>Renews the lease of a job on a connection of its own: the conversion is busy with the other.</summary>
public interface ILeaseRenewal
{
    /// <summary>The job stays this instance's until <paramref name="until"/>; false when it no longer was.</summary>
    Task<bool> RenewAsync(Guid jobId, DateTimeOffset until, CancellationToken cancellationToken);
}
