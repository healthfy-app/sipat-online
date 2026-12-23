namespace SipatOnline.Learning.Infrastructure.Certificates.Archive;

/// <summary>The pace of the certificate worker (<see cref="CertificateArchiveWorker"/>).</summary>
public sealed class CertificateArchiveOptions
{
    public const string SectionName = "SipatOnline:CertificateArchive";

    /// <summary>A round at most this far from the last one, even with no certificate issued.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// The least time between two rounds: on a busy day each issued certificate wakes the worker, and this keeps the
    /// rounds from running back to back against the participants' requests. The signals of the pause are kept.
    /// </summary>
    public TimeSpan Pause { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// How often it checks the place of every certificate already saved (someone changed company, unit, sector or
    /// name). In between, a round looks only at the certificates not saved yet.
    /// </summary>
    public TimeSpan FullSweep { get; set; } = TimeSpan.FromDays(1);

    public bool IsValid => Pause > TimeSpan.Zero && Interval > Pause && FullSweep >= Interval;
}
