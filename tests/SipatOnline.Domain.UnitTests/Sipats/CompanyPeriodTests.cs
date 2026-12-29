using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Domain.UnitTests.Sipats;

public sealed class CompanyPeriodTests
{
    private static readonly Guid Aurora = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid Boreal = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");
    private static readonly Guid Cedro = Guid.Parse("cccccccc-0000-0000-0000-000000000003");
    private static readonly CalendarSpan December = CalendarSpan.Of(new DateOnly(2026, 12, 1), 1, new DateOnly(2026, 12, 28)).Value;
    private static readonly Dictionary<Guid, DateOnly> NoTerms = [];

    [Fact]
    public void A_company_is_one_line_from_its_first_day_to_the_day_it_closes_whatever_trainings_it_has()
    {
        var units = new[] { "Matriz", "Filial" }.Select(unit => Training(Aurora, unit, true, (12, 14), (12, 31), 14, 15, 16)).ToArray();
        var terms = new Dictionary<Guid, DateOnly> { [Aurora] = new(2027, 1, 31) };

        var period = Assert.Single(CompanyPeriod.Of(December, SipatCalendar.Of(December, units, terms)));

        Assert.Equal((Aurora, 2, true), (period.CompanyId, period.Trainings, period.IsOut));
        Assert.Equal([Day(12, 14), Day(12, 15), Day(12, 16)], period.Held);
        Assert.Equal([new CalendarStretch(Day(12, 14), new DateOnly(2027, 1, 31))], period.Stretches);
    }

    [Fact]
    public void Trainings_that_meet_are_one_stretch_and_with_days_between_them_they_are_two()
    {
        var trainings = new[]
        {
            Training(Aurora, "Reciclagem", true, (12, 21), (12, 23)),
            Training(Aurora, "Integração", true, (12, 1), (12, 3)),
            // it starts the day after the one before it ends
            Training(Aurora, "SIPAT 2026", true, (12, 4), (12, 11)),
        };

        var period = Assert.Single(CompanyPeriod.Of(December, SipatCalendar.Of(December, trainings, NoTerms)));

        Assert.Equal([new CalendarStretch(Day(12, 1), Day(12, 11)), new CalendarStretch(Day(12, 21), Day(12, 23))], period.Stretches);
        // with no dated day, each is held on its first one
        Assert.Equal([Day(12, 1), Day(12, 4), Day(12, 21)], period.Held);
    }

    [Fact]
    public void Only_the_days_of_the_months_are_held_in_them_and_a_draft_alone_is_still_a_plan()
    {
        var draft = Training(Aurora, "SIPAT 2026", false, (11, 28), (12, 2), 30, 1);

        var period = Assert.Single(CompanyPeriod.Of(December, SipatCalendar.Of(December, [draft], NoTerms)));

        Assert.Equal([Day(12, 1)], period.Held);
        Assert.Equal([new CalendarStretch(Day(11, 28), Day(12, 2))], period.Stretches);
        Assert.False(period.IsOut);
    }

    [Fact]
    public void Who_has_training_in_the_months_comes_before_who_is_only_open_in_them()
    {
        var trainings = new[]
        {
            // over in November, and its company is open until the 20th of December
            Training(Cedro, "SIPAT Cedro", true, (11, 2), (11, 6)),
            Training(Boreal, "SIPAT Boreal", true, (12, 14), (12, 18)),
            Training(Aurora, "SIPAT Aurora", true, (12, 7), (12, 11)),
        };
        var terms = new Dictionary<Guid, DateOnly> { [Cedro] = Day(12, 20) };

        var periods = CompanyPeriod.Of(December, SipatCalendar.Of(December, trainings, terms)).Order(CompanyPeriod.ByStart).ToList();

        Assert.Equal([Aurora, Boreal, Cedro], periods.Select(period => period.CompanyId));
        Assert.Equal([true, true, false], periods.Select(period => period.HasTraining));
        Assert.Equal([Day(12, 7), Day(12, 14), Day(11, 2)], periods.Select(period => period.Starts));
        Assert.Equal([new CalendarStretch(Day(11, 2), Day(12, 20))], periods[2].Stretches);
    }

    /// <summary>A training of 2026; with <paramref name="dated"/>, its days with a date, each in the month it falls in from the first day on.</summary>
    private static CalendarTraining Training(Guid company, string title, bool isOut, (int Month, int Day) first, (int Month, int Day) last, params int[] dated)
    {
        var start = Day(first.Month, first.Day);
        // a day of the month before the first one is of the month after it
        var days = dated.Select(day => new CalendarDay(day >= start.Day ? new DateOnly(2026, start.Month, day) : new DateOnly(2026, start.Month, 1).AddMonths(1).AddDays(day - 1), $"Dia {day}"));
        return new(Guid.NewGuid(), company, title, isOut, TrainingStretch.Of(Midnight(start), Midnight(Day(last.Month, last.Day)).AddDays(1), days));
    }

    private static DateOnly Day(int month, int day) => new(2026, month, day);

    private static DateTimeOffset Midnight(DateOnly day) => new(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}
