namespace SipatOnline.IntegrationTests;

/// <summary>
/// The real clock until a test stops it. What the server counts per minute is then counted in one minute, however long
/// the attempts take: with the clock running, the minute can turn in the middle and the count starts again.
/// </summary>
internal sealed class StoppableClock : TimeProvider
{
    private DateTimeOffset? stoppedAt;

    public override DateTimeOffset GetUtcNow() => stoppedAt ?? base.GetUtcNow();

    public void Stop() => stoppedAt = base.GetUtcNow();
}
