using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Domain.UnitTests.Learning.Progress;

public sealed class DayProgressTests
{
    [Theory]
    [InlineData(3, 3, true)]
    [InlineData(3, 2, false)]
    [InlineData(3, 0, false)]
    // a day with nothing to watch is never over
    [InlineData(0, 0, false)]
    public void A_day_is_done_when_every_video_that_counts_was_finished(int lessons, int completed, bool done) =>
        Assert.Equal(done, DayProgress.IsDone(lessons, completed));

    [Theory]
    [InlineData(2, 0, 1000, 0, 0)]
    [InlineData(2, 1, 1000, 500, 50)]
    [InlineData(2, 1, 1000, 339, 33)]
    // the time is all there, and one video is still missing: no screen says the day is over
    [InlineData(2, 1, 1000, 1000, 99)]
    // a video counts as finished at its threshold: the day is over with less than all of its time
    [InlineData(2, 2, 1000, 900, 100)]
    [InlineData(2, 0, 0, 0, 0)]
    [InlineData(0, 0, 0, 0, 0)]
    public void The_percentage_is_the_time_watched_and_a_hundred_is_only_for_who_finished(
        int lessons, int completed, long total, long watched, int percentage) =>
        Assert.Equal(percentage, DayProgress.Percentage(lessons, completed, total, watched));
}
