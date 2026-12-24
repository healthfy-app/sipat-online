namespace SipatOnline.Learning.Application;

/// <summary>Wakes a worker of this instance now, instead of the next time it looks. Many calls before it wakes are worth one.</summary>
public abstract class WorkerSignal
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
            // already signalled: the round it starts takes everything that came before it
        }
    }

    public Task WaitAsync(TimeSpan timeout, CancellationToken cancellationToken) =>
        pending.WaitAsync(timeout, cancellationToken);
}
