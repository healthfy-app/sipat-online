namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// One at a time for each order: of two clicks that come together, the second finds the charge of the first instead of making
/// another. It is kept in this server's memory, since one server charges for the site; a few orders may share a turn, which
/// only makes one of them wait a moment.
/// </summary>
public sealed class OrderTurns : IDisposable
{
    private const int Doors = 64;

    private readonly SemaphoreSlim[] doors = [.. Enumerable.Range(0, Doors).Select(_ => new SemaphoreSlim(1, 1))];

    /// <summary>Waits for the order's turn and runs the step in it.</summary>
    public async Task<T> TakeAsync<T>(Guid order, Func<Task<T>> step, CancellationToken cancellationToken)
    {
        var door = doors[(uint)order.GetHashCode() % Doors];
        await door.WaitAsync(cancellationToken);
        try
        {
            return await step();
        }
        finally
        {
            door.Release();
        }
    }

    public void Dispose()
    {
        foreach (var door in doors) door.Dispose();
    }
}
