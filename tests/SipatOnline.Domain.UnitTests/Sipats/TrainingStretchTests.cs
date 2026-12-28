using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Domain.UnitTests.Sipats;

public sealed class TrainingStretchTests
{
    [Fact]
    public void It_goes_from_the_day_it_starts_to_the_day_before_its_end()
    {
        var stretch = TrainingStretch.Of(Midnight(2026, 12, 7), Midnight(2026, 12, 12), []);

        Assert.Equal((new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 11)), (stretch.First, stretch.Last));
        Assert.Empty(stretch.Days);
    }

    [Fact]
    public void With_a_limit_date_it_can_be_taken_past_its_last_dated_day()
    {
        var stretch = TrainingStretch.Of(Midnight(2026, 12, 7), Midnight(2026, 12, 19), [Day(7, "Abertura"), Day(8, "Ergonomia")]);

        Assert.Equal(new DateOnly(2026, 12, 18), stretch.Last);
        Assert.Equal([Day(7, "Abertura"), Day(8, "Ergonomia")], stretch.Days);
    }

    [Fact]
    public void Its_days_come_in_order_one_for_each_date_and_only_the_ones_inside_it()
    {
        var stretch = TrainingStretch.Of(Midnight(2026, 12, 7), Midnight(2026, 12, 10),
            [Day(9, "Encerramento"), Day(7, "Abertura"), Day(6, "Antes"), Day(10, "Depois"), Day(7, "Boas-vindas")]);

        Assert.Equal([Day(7, "Abertura · Boas-vindas"), Day(9, "Encerramento")], stretch.Days);
    }

    [Fact]
    public void One_that_ends_before_its_first_day_is_over_in_brasilia_has_that_day_alone()
    {
        var starts = new DateTimeOffset(2026, 12, 7, 0, 30, 0, TimeSpan.Zero);

        var stretch = TrainingStretch.Of(starts, starts.AddMinutes(30), []);

        Assert.Equal((new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 7)), (stretch.First, stretch.Last));
    }

    private static DateTimeOffset Midnight(int year, int month, int day) => new(year, month, day, 0, 0, 0, TimeSpan.Zero);

    private static CalendarDay Day(int day, string title) => new(new DateOnly(2026, 12, day), title);
}
