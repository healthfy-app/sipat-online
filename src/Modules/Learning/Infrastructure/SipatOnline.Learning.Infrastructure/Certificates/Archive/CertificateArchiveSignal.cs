namespace SipatOnline.Learning.Infrastructure.Certificates.Archive;

/// <summary>Wakes the archive as soon as a certificate is issued, instead of at its next round.</summary>
public sealed class CertificateArchiveSignal
{
    private readonly SemaphoreSlim pending = new(0, 1);

    public void Notify()
    {
        try
        {
            pending.Release();
        }
        catch (SemaphoreFullException)
        {
            // already signalled; one round takes every certificate issued before it
        }
    }

    public Task WaitAsync(TimeSpan timeout, CancellationToken cancellationToken) =>
        pending.WaitAsync(timeout, cancellationToken);
}
