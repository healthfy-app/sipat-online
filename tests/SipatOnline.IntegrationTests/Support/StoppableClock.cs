namespace SipatOnline.IntegrationTests.Support;

/// <summary>
/// The real clock until a test stops it. What the server counts per minute is then counted in one minute, however long
/// the attempts take: with the clock running, the minute can turn in the middle and the count starts again. It can also be
/// taken ahead, to the hour of what the server does by itself.
/// </summary>
internal sealed class StoppableClock : TimeProvider
{
    private DateTimeOffset? stoppedAt;
    private TimeSpan ahead;

    public override DateTimeOffset GetUtcNow() => stoppedAt ?? base.GetUtcNow() + ahead;

    public void Stop() => stoppedAt = GetUtcNow();

    /// <summary>Goes to this moment and keeps running from it.</summary>
    public void GoTo(DateTimeOffset moment) => ahead = moment - base.GetUtcNow();
}
