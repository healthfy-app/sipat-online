using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Application.UnitTests.Engagement;

public sealed class ChatPeriodTests
{
    [Fact]
    public void The_days_of_an_export_are_whole_days_of_Brasilia()
    {
        var week = new ChatPeriod(new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 11));

        Assert.Equal(new DateTimeOffset(2026, 12, 7, 3, 0, 0, TimeSpan.Zero), week.Since);
        Assert.Equal(new DateTimeOffset(2026, 12, 12, 3, 0, 0, TimeSpan.Zero), week.Until);
    }
}
