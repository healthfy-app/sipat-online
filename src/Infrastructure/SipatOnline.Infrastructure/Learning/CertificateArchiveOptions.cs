namespace SipatOnline.Infrastructure.Learning;

/// <summary>The pace of the certificate worker (<see cref="CertificateArchiveWorker"/>).</summary>
public static class CertificateArchiveOptions
{
    /// <summary>A round at most this far from the last one, even with no certificate issued.</summary>
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

    /// <summary>
    /// The least time between two rounds: on a busy day each issued certificate wakes the worker, and this keeps the
    /// rounds from running back to back against the participants' requests. The signals of the pause are kept.
    /// </summary>
    public static readonly TimeSpan Pause = TimeSpan.FromSeconds(30);

    /// <summary>
    /// How often it checks the place of every certificate already saved (someone changed company, unit, sector or
    /// name). In between, a round looks only at the certificates not saved yet.
    /// </summary>
    public static readonly TimeSpan FullSweep = TimeSpan.FromDays(1);
}
