using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Domain.UnitTests.Sipats;

public sealed class SipatCalendarTests
{
    private static readonly Guid Aurora = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid Boreal = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");
    private static readonly CalendarSpan December = CalendarSpan.Of(new DateOnly(2026, 12, 1), 1, new DateOnly(2026, 12, 28)).Value;
    private static readonly CalendarSpan January = CalendarSpan.Of(new DateOnly(2027, 1, 1), 1, new DateOnly(2026, 12, 28)).Value;

    [Fact]
    public void The_last_training_a_company_has_out_carries_the_day_the_company_closes()
    {
        var first = Training(Aurora, "Integração", true, (12, 1), (12, 3));
        var last = Training(Aurora, "SIPAT 2026", true, (12, 7), (12, 11));
        var draft = Training(Aurora, "Reciclagem", false, (12, 14), (12, 18));
        var other = Training(Boreal, "SIPAT Boreal", true, (12, 7), (12, 11));

        var shown = SipatCalendar.Of(December, [last, draft, first, other], new Dictionary<Guid, DateOnly> { [Aurora] = new(2027, 1, 10) });

        Assert.Equal(["Integração", "SIPAT 2026", "SIPAT Boreal", "Reciclagem"], shown.Select(training => training.Title));
        Assert.Equal([null, new DateOnly(2027, 1, 10), null, null], shown.Select(training => training.CompanyOpenUntil));
        Assert.Equal(new DateOnly(2027, 1, 10), shown[1].Until);
        Assert.Equal(new DateOnly(2026, 12, 18), shown[3].Until);
    }

    [Fact]
    public void A_company_with_nothing_out_has_the_day_it_closes_on_its_last_draft()
    {
        var first = Training(Aurora, "Integração", false, (12, 1), (12, 3));
        var last = Training(Aurora, "SIPAT 2026", false, (12, 7), (12, 11));

        var shown = SipatCalendar.Of(December, [last, first], new Dictionary<Guid, DateOnly> { [Aurora] = new(2027, 1, 10) });

        Assert.Equal([null, new DateOnly(2027, 1, 10)], shown.Select(training => training.CompanyOpenUntil));
    }

    [Fact]
    public void The_one_that_carries_the_day_is_the_same_whatever_months_are_asked()
    {
        var december = Training(Aurora, "SIPAT 2026", true, (12, 7), (12, 11));
        var later = Training(Aurora, "Reciclagem", true, (12, 21), (12, 23));
        var terms = new Dictionary<Guid, DateOnly> { [Aurora] = new(2027, 1, 10) };

        var inDecember = SipatCalendar.Of(December, [december, later], terms);
        var inJanuary = SipatCalendar.Of(January, [december, later], terms);

        Assert.Equal([("SIPAT 2026", null), ("Reciclagem", new DateOnly(2027, 1, 10))], inDecember.Select(training => (training.Title, training.CompanyOpenUntil)));
        Assert.Equal(["Reciclagem"], inJanuary.Select(training => training.Title));
    }

    [Fact]
    public void A_training_that_ended_before_the_months_stays_while_its_company_is_open_in_them()
    {
        var closing = Training(Aurora, "SIPAT 2026", true, (12, 7), (12, 11));
        var earlier = Training(Aurora, "Integração", true, (12, 1), (12, 3));
        var gone = Training(Boreal, "SIPAT Boreal", true, (12, 7), (12, 11));

        var shown = SipatCalendar.Of(January, [closing, earlier, gone], new Dictionary<Guid, DateOnly> { [Aurora] = new(2027, 1, 10) });

        Assert.Equal(["SIPAT 2026"], shown.Select(training => training.Title));
    }

    [Fact]
    public void A_company_alone_has_every_training_whole_with_the_day_it_closes_on_the_one_the_months_have_it_on()
    {
        var first = Training(Aurora, "Integração", true, (12, 1), (12, 3));
        var last = Training(Aurora, "SIPAT 2026", true, (12, 7), (12, 11));
        var terms = new Dictionary<Guid, DateOnly> { [Aurora] = new(2027, 1, 10) };

        var whole = SipatCalendar.Whole([last, first], terms);

        // nothing is left out for the months it is in: the one that ended before January is there too
        Assert.Equal([("Integração", null), ("SIPAT 2026", new DateOnly(2027, 1, 10))], whole.Select(training => (training.Title, training.CompanyOpenUntil)));
        Assert.Equal(whole[1].Until, Assert.Single(SipatCalendar.Of(January, [last, first], terms)).Until);
        Assert.All(SipatCalendar.Whole([last, first], new Dictionary<Guid, DateOnly>()), training => Assert.Null(training.CompanyOpenUntil));
    }

    [Fact]
    public void The_numbers_of_some_months_count_who_is_on_the_calendar_in_them_and_the_days_only_who_has_training()
    {
        var terms = new Dictionary<Guid, DateOnly> { [Aurora] = new(2027, 1, 10) };
        var shown = SipatCalendar.Whole([Training(Aurora, "SIPAT 2026", true, (12, 7), (12, 11)), Training(Boreal, "SIPAT Boreal", true, (12, 7), (12, 11))], terms);

        var december = CalendarCounts.Of(December, shown);
        var january = CalendarCounts.Of(January, shown);

        Assert.Equal((2, 2, 2), (december.Companies, december.Trainings, Assert.Single(december.Months).Companies));
        Assert.Equal([new DayCount(new DateOnly(2026, 12, 7), 2)], december.Days);
        // in January nobody has a day of training, and the company that is still open is one of the month's
        Assert.Equal((1, 1, 0), (january.Companies, january.Trainings, Assert.Single(january.Months).Companies));
        Assert.Empty(january.Days);
    }

    [Fact]
    public void A_company_that_closes_before_its_training_ends_does_not_shorten_it()
    {
        var training = Training(Aurora, "SIPAT 2026", true, (12, 7), (12, 11));

        var shown = Assert.Single(SipatCalendar.Of(December, [training], new Dictionary<Guid, DateOnly> { [Aurora] = new(2026, 12, 9) }));

        Assert.Equal((new DateOnly(2026, 12, 9), new DateOnly(2026, 12, 11)), (shown.CompanyOpenUntil, shown.Until));
    }

    private static CalendarTraining Training(Guid company, string title, bool isOut, (int Month, int Day) first, (int Month, int Day) last) => new(
        Guid.NewGuid(),
        company,
        title,
        isOut,
        TrainingStretch.Of(Midnight(first.Month, first.Day), Midnight(last.Month, last.Day).AddDays(1), []));

    private static DateTimeOffset Midnight(int month, int day) => new(2026, month, day, 0, 0, 0, TimeSpan.Zero);
}
