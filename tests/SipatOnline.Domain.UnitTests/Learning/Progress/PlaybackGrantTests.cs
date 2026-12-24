using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Domain.UnitTests.Learning.Progress;

public sealed class PlaybackGrantTests
{
    private static readonly DateTimeOffset Opened = new(2027, 3, 10, 15, 0, 0, TimeSpan.Zero);
    private static readonly Guid Person = Guid.NewGuid();
    private static readonly Guid Lesson = Guid.NewGuid();
    private readonly PlaybackGrant grant = PlaybackGrant.Open(Person, Lesson, Guid.NewGuid(), 60_000, Opened, TimeSpan.FromHours(2));

    [Fact]
    public void What_is_accepted_stays_in_it_joined()
    {
        Assert.True(grant.Accept(Person, Lesson, 0, 10_000, Opened.AddSeconds(10)));
        Assert.True(grant.Accept(Person, Lesson, 8_000, 20_000, Opened.AddSeconds(20)));

        Assert.Equal([new WatchedRange(0, 20_000)], grant.WatchedRanges);
    }

    [Fact]
    public void Nobody_else_and_no_other_video_counts_in_it()
    {
        Assert.False(grant.Accept(Guid.NewGuid(), Lesson, 0, 1_000, Opened.AddSeconds(10)));
        Assert.False(grant.Accept(Person, Guid.NewGuid(), 0, 1_000, Opened.AddSeconds(10)));

        Assert.Empty(grant.WatchedRanges);
    }

    [Fact]
    public void A_stretch_that_cannot_be_true_leaves_the_others_as_they_were()
    {
        Assert.True(grant.Accept(Person, Lesson, 0, 10_000, Opened.AddSeconds(10)));

        // more than the clock allows, past the end of the video, and after the session is over
        Assert.False(grant.Accept(Person, Lesson, 10_000, 60_000, Opened.AddSeconds(11)));
        Assert.False(grant.Accept(Person, Lesson, 50_000, 60_001, Opened.AddMinutes(5)));
        Assert.False(grant.Accept(Person, Lesson, 10_000, 20_000, Opened.AddHours(2).AddTicks(1)));

        Assert.Equal([new WatchedRange(0, 10_000)], grant.WatchedRanges);
    }

    [Fact]
    public void It_lasts_what_it_was_opened_for() =>
        Assert.Equal((Opened, Opened.AddHours(2)), (grant.StartedAt, grant.ExpiresAt));
}
