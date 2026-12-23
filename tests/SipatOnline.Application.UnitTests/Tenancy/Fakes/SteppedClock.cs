namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>A clock the test moves by hand.</summary>
internal sealed class SteppedClock(DateTimeOffset start) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = start;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override DateTimeOffset GetUtcNow() => Now;

    /// <summary>What is measured moves with it too.</summary>
    public override long GetTimestamp() => Now.UtcTicks;
}
