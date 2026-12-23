namespace SipatOnline.Learning.Application.Certificates.Archive;

/// <summary>
/// When the place of every certificate is checked: at start, and then once in a while. One for the whole process; a check
/// that failed is not counted, so the next round makes it.
/// </summary>
public sealed class CertificateSweep(TimeProvider clock, TimeSpan every)
{
    private long? last;

    public bool IsDue => last is not { } done || clock.GetElapsedTime(done) >= every;

    public void Done() => last = clock.GetTimestamp();
}
