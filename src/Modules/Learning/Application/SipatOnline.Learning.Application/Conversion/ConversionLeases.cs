namespace SipatOnline.Learning.Application.Conversion;

/// <summary>Starts the lease of a job this instance claimed (see <see cref="ConversionLease"/>).</summary>
public sealed class ConversionLeases(ILeaseRenewal renewal, ConversionSettings settings, ILeaseLog log, TimeProvider clock)
{
    public ConversionLease Start(Guid jobId) => ConversionLease.Start(jobId, renewal, settings, log, clock);
}
