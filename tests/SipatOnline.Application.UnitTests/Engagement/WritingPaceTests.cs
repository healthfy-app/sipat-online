using Microsoft.Extensions.Options;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Infrastructure.Paces;

namespace SipatOnline.Application.UnitTests.Engagement;

public sealed class WritingPaceTests
{
    [Fact]
    public void Who_stopped_writing_is_forgotten_and_who_writes_keeps_to_the_limit()
    {
        var clock = new SteppedClock(new DateTimeOffset(2026, 12, 7, 11, 0, 0, TimeSpan.Zero));
        var pace = new WritingPace(Options.Create(new WritingPaceOptions { Writes = 2, Window = TimeSpan.FromMinutes(1) }), clock);
        var ana = Guid.NewGuid();
        for (var person = 0; person < 50; person++) Assert.True(pace.MayWrite(Guid.NewGuid()));

        clock.Now += TimeSpan.FromSeconds(50);
        Assert.Equal([true, true, false], new[] { pace.MayWrite(ana), pace.MayWrite(ana), pace.MayWrite(ana) });
        Assert.Equal(51, pace.Remembered);

        // the fifty wrote 70 seconds ago and leave; Ana wrote 20 seconds ago, and forgetting them does not give her another turn
        clock.Now += TimeSpan.FromSeconds(20);
        Assert.False(pace.MayWrite(ana));
        Assert.Equal(1, pace.Remembered);

        clock.Now += TimeSpan.FromSeconds(41);
        Assert.True(pace.MayWrite(ana));
    }
}
