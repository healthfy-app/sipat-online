namespace SipatOnline.Learning.Application.Conversion;

/// <summary>Renews the lease of a job on a connection of its own: the conversion is busy with the other.</summary>
public interface ILeaseRenewal
{
    /// <summary>The job stays this instance's until <paramref name="until"/>; false when it no longer was.</summary>
    Task<bool> RenewAsync(Guid jobId, DateTimeOffset until, CancellationToken cancellationToken);
}
