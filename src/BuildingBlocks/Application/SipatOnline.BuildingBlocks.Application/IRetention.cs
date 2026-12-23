namespace SipatOnline.BuildingBlocks.Application;

/// <summary>
/// Something kept for a time and then deleted for good. Each module says what it keeps and for how long; one worker runs
/// them all, once a day.
/// </summary>
public interface IRetention
{
    /// <summary>What is deleted, in the plural, as the log says it ("chat messages").</summary>
    string Subject { get; }

    /// <summary>Deletes what is past its time at <paramref name="now"/>, and gives how many.</summary>
    Task<int> PurgeAsync(DateTimeOffset now, CancellationToken cancellationToken);
}
