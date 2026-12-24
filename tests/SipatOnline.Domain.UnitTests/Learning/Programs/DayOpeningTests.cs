using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Domain.UnitTests.Learning.Programs;

public sealed class DayOpeningTests
{
    [Theory]
    [InlineData("2026-12-08T02:59:59Z", true)]
    [InlineData("2026-12-08T03:00:00Z", false)]
    public void A_day_opens_at_midnight_in_Brasilia(string now, bool closed)
    {
        var clock = new Clock(DateTimeOffset.Parse(now, System.Globalization.CultureInfo.InvariantCulture));
        var date = new DateOnly(2026, 12, 8);

        Assert.Equal(closed, DayOpening.IsClosed(date, clock));
        Assert.Equal(closed, DayOpening.Refusal(date, clock) is not null);
    }

    [Fact]
    public void A_day_that_opened_stays_open_and_one_without_a_date_always_was()
    {
        var clock = new Clock(new DateTimeOffset(2026, 12, 8, 12, 0, 0, TimeSpan.Zero));

        Assert.False(DayOpening.IsClosed(new DateOnly(2026, 12, 1), clock));
        Assert.False(DayOpening.IsClosed(null, clock));
        Assert.Contains("09/12/2026", DayOpening.Refusal(new DateOnly(2026, 12, 9), clock)!.Message, StringComparison.Ordinal);
    }

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
