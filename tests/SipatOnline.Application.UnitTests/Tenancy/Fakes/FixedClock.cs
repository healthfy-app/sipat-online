namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>A clock that always tells the same time.</summary>
internal sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
