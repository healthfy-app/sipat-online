using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Application.Calendar;
using SipatOnline.Sipats.Domain.Calendar;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Application.UnitTests.Sipats;

public sealed class GetSipatCalendarTests
{
    private static readonly Guid Aurora = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid Boreal = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");
    private static readonly Guid Cedro = Guid.Parse("cccccccc-0000-0000-0000-000000000003");

    // 01:30 UTC of the 29th is still the 28th in Brasília
    private static readonly FixedClock Clock = new(new DateTimeOffset(2026, 12, 29, 1, 30, 0, TimeSpan.Zero));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_the_operation_on_its_own_address_sees_the_calendar(bool operatorInsideTheCompany)
    {
        var reading = new Reading(new SipatCalendarRows([], []));
        var actor = operatorInsideTheCompany ? FakeCurrentActor.Operator : FakeCurrentActor.Administrator;

        var result = await new GetSipatCalendar(actor, new FakeTenantContext(Aurora), reading, Clock).HandleAsync(new GetSipatCalendarQuery(null, null), default);

        Refused.With(result, "sipat.calendar.forbidden", ErrorKind.Forbidden);
        Assert.Null(reading.Asked);
    }

    [Fact]
    public async Task With_nothing_asked_it_reads_the_months_from_the_one_it_is_in_brasilia()
    {
        var reading = new Reading(new SipatCalendarRows([], []));

        var calendar = (await Read(reading, new GetSipatCalendarQuery(null, null))).Value;

        Assert.Equal(new DateOnly(2026, 12, 28), calendar.Today);
        Assert.Equal((new DateOnly(2026, 12, 1), new DateOnly(2027, 2, 28)), (calendar.Span.From, calendar.Span.To));
        Assert.Equal(calendar.Span, reading.Asked);
    }

    [Fact]
    public async Task Months_it_cannot_show_are_refused_before_anything_is_read()
    {
        var reading = new Reading(new SipatCalendarRows([], []));

        var result = await Read(reading, new GetSipatCalendarQuery(null, CalendarSpan.MaximumMonths + 1));

        Refused.With(result, "sipat.calendar.months", ErrorKind.Validation);
        Assert.Null(reading.Asked);
    }

    [Fact]
    public async Task It_shows_what_is_out_and_what_is_a_draft_and_leaves_out_the_company_with_nothing_in_the_months()
    {
        var rows = new SipatCalendarRows(
            [new(Aurora, "Aurora", null, false, new DateOnly(2027, 1, 10)), new(Boreal, "Boreal", null, true, new DateOnly(2026, 11, 20))],
            [
                Row(Aurora, "SIPAT 2026", SipatEventStatus.Published, (2026, 12, 7), (2026, 12, 12), new CalendarDay(new DateOnly(2026, 12, 7), "Abertura")),
                Row(Aurora, "Reciclagem", SipatEventStatus.Draft, (2027, 1, 18), (2027, 1, 20)),
                // it ended before the months, and so did its company
                Row(Boreal, "SIPAT Boreal", SipatEventStatus.Draft, (2026, 9, 1), (2026, 9, 5)),
            ]);

        var calendar = (await Read(new Reading(rows), new GetSipatCalendarQuery(new DateOnly(2026, 12, 15), 2))).Value;

        Assert.Equal(["Aurora"], calendar.Companies.Select(company => company.Name));
        Assert.Equal([("SIPAT 2026", true), ("Reciclagem", false)], calendar.Trainings.Select(training => (training.Title, training.IsOut)));
        var sipat = calendar.Trainings[0];
        Assert.Equal((new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 11), new DateOnly(2027, 1, 10)), (sipat.When.First, sipat.When.Last, sipat.CompanyOpenUntil));
        Assert.Equal([new CalendarDay(new DateOnly(2026, 12, 7), "Abertura")], sipat.When.Days);
    }

    [Fact]
    public async Task The_year_counts_companies_and_the_day_says_who_they_are()
    {
        var monday = new DateOnly(2026, 12, 7);
        var rows = new SipatCalendarRows(
            [new(Aurora, "Aurora", null, false, null), new(Boreal, "Boreal", null, true, null)],
            [
                Row(Aurora, "Matriz", SipatEventStatus.Published, (2026, 12, 7), (2026, 12, 31), new CalendarDay(monday, "Dia 1"), new CalendarDay(monday.AddDays(1), "Dia 2")),
                Row(Aurora, "Filial", SipatEventStatus.Published, (2026, 12, 7), (2026, 12, 31), new CalendarDay(monday, "Dia 1")),
                // no day of it has a date: it is held on its first one
                Row(Boreal, "Reciclagem", SipatEventStatus.Draft, (2026, 12, 7), (2026, 12, 12)),
            ]);
        var (actor, nowhere, reading) = (FakeCurrentActor.Operator, new FakeTenantContext(null), new Reading(rows));

        var clients = (await new GetCalendarYear(actor, nowhere, reading, Clock).HandleAsync(new(2026, new(Drafts: true, Demos: false)), default)).Value;
        var everyone = (await new GetCalendarYear(actor, nowhere, reading, Clock).HandleAsync(new(2026, new(Drafts: true, Demos: true)), default)).Value;

        // two trainings of the same company on the day are one company
        Assert.Equal([new DayCount(monday, 1), new DayCount(monday.AddDays(1), 1)], clients.Counts.Days);
        Assert.Equal((1, 2, 1, true), (clients.Counts.Companies, clients.Counts.Trainings, clients.Counts.Months[11].Companies, clients.HasDemos));
        Assert.Equal([new DayCount(monday, 2), new DayCount(monday.AddDays(1), 1)], everyone.Counts.Days);

        var day = (await new GetCalendarDay(actor, nowhere, reading).HandleAsync(new(monday, new(Drafts: true, Demos: false)), default)).Value;
        Assert.Equal(["Aurora"], day.Companies.Select(company => company.Name));
        Assert.Equal(2, day.InTraining.Held.Count);
        Assert.Empty(day.OnlyOpen);
        var later = (await new GetCalendarDay(actor, nowhere, reading).HandleAsync(new(monday.AddDays(10), new(Drafts: true, Demos: true)), default)).Value;
        Assert.Empty(later.InTraining.Held);
        Assert.Equal(["Aurora"], later.OnlyOpen.Select(company => company.Name));
        // the day asks only for the trainings that are of it, not for the whole month nor for the companies still open
        Assert.Equal((monday.AddDays(10), monday.AddDays(10)), reading.Between);
    }

    [Fact]
    public async Task The_year_has_the_companies_that_are_only_still_open_in_it_with_no_day_of_theirs_to_count()
    {
        var rows = new SipatCalendarRows(
            [new(Aurora, "Aurora", null, false, new DateOnly(2027, 1, 31)), new(Boreal, "Boreal", null, true, new DateOnly(2027, 2, 10)), new(Cedro, "Cedro", null, false, new DateOnly(2026, 12, 20))],
            [
                Row(Aurora, "Matriz", SipatEventStatus.Published, (2026, 12, 7), (2026, 12, 19)),
                Row(Aurora, "Filial", SipatEventStatus.Published, (2026, 12, 7), (2026, 12, 12)),
                Row(Boreal, "Demonstração", SipatEventStatus.Published, (2026, 11, 2), (2026, 11, 7)),
                // it closed before the year started
                Row(Cedro, "SIPAT Cedro", SipatEventStatus.Published, (2026, 11, 2), (2026, 11, 7)),
            ]);
        var (actor, nowhere, reading) = (FakeCurrentActor.Operator, new FakeTenantContext(null), new Reading(rows));

        var clients = (await new GetCalendarYear(actor, nowhere, reading, Clock).HandleAsync(new(2027, new(Drafts: true, Demos: false)), default)).Value;
        var everyone = (await new GetCalendarYear(actor, nowhere, reading, Clock).HandleAsync(new(2027, new(Drafts: true, Demos: true)), default)).Value;

        // no day of the year has training, and the company open until the end of January is one of the year's, with the
        // training that carries the day it closes
        Assert.Empty(clients.Counts.Days);
        Assert.All(clients.Counts.Months, month => Assert.Equal(0, month.Companies));
        Assert.Equal((1, 1), (clients.Counts.Companies, clients.Counts.Trainings));
        Assert.Equal((2, 2), (everyone.Counts.Companies, everyone.Counts.Trainings));
        // the demonstration that is only open is there to show or to hide
        Assert.True(clients.HasDemos);
        // it is read as the months are, with the companies still open, and not by the days of the trainings
        Assert.Equal(CalendarSpan.OfYear(2027).Value, reading.Asked);
        Assert.Null(reading.Between);
    }

    [Fact]
    public async Task The_month_has_a_line_for_each_company_and_comes_a_page_at_a_time()
    {
        var rows = new SipatCalendarRows(
            [new(Aurora, "Aurora", null, false, new DateOnly(2027, 1, 10)), new(Boreal, "Boreal", null, true, null), new(Cedro, "Cedro", null, false, new DateOnly(2026, 12, 20))],
            [
                Row(Boreal, "SIPAT Boreal", SipatEventStatus.Draft, (2026, 12, 7), (2026, 12, 12)),
                Row(Aurora, "Matriz", SipatEventStatus.Published, (2026, 12, 7), (2026, 12, 12), new CalendarDay(new DateOnly(2026, 12, 7), "Dia 1"), new CalendarDay(new DateOnly(2026, 12, 8), "Dia 2")),
                Row(Aurora, "Filial", SipatEventStatus.Published, (2026, 12, 7), (2026, 12, 12)),
                // over before the month, with its company still open in it
                Row(Cedro, "SIPAT Cedro", SipatEventStatus.Published, (2026, 11, 2), (2026, 11, 7)),
            ]);
        var everything = new CalendarChoice(Drafts: true, Demos: true);

        var first = (await Periods(new Reading(rows), new(new DateOnly(2026, 12, 15), everything, null, new PageRequest(0, 2)))).Value;
        var second = (await Periods(new Reading(rows), new(new DateOnly(2026, 12, 15), everything, null, new PageRequest(2, 2)))).Value;

        // who has training in the month first, by name where they start together; who is only open after them
        Assert.Equal(["Aurora", "Boreal"], first.Lines.Items.Select(line => line.Company.Name));
        Assert.Equal(["Cedro"], second.Lines.Items.Select(line => line.Company.Name));
        Assert.Equal((3, 3), (first.Lines.TotalCount, second.Lines.TotalCount));
        Assert.Equal((new DateOnly(2026, 12, 28), new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)), (first.Today, first.Span.From, first.Span.To));
        var aurora = first.Lines.Items[0].Period;
        Assert.Equal((2, true), (aurora.Trainings, aurora.IsOut));
        Assert.Equal([new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 8)], aurora.Held);
        Assert.Equal([new CalendarStretch(new DateOnly(2026, 12, 7), new DateOnly(2027, 1, 10))], aurora.Stretches);
        Assert.False(first.Lines.Items[1].Period.IsOut);
        Assert.Equal([new CalendarStretch(new DateOnly(2026, 11, 2), new DateOnly(2026, 12, 20))], second.Lines.Items[0].Period.Stretches);

        var clients = (await Periods(new Reading(rows), new(new DateOnly(2026, 12, 15), new(Drafts: true, Demos: false), " ced ", new PageRequest(0, 100)))).Value;
        Assert.Equal(["Cedro"], clients.Lines.Items.Select(line => line.Company.Name));
        var hidden = (await Periods(new Reading(rows), new(new DateOnly(2026, 12, 15), new(Drafts: true, Demos: false), "bore", new PageRequest(0, 100)))).Value;
        Assert.Equal(0, hidden.Lines.TotalCount);
    }

    [Fact]
    public async Task A_page_of_the_month_it_cannot_give_is_refused_before_anything_is_read()
    {
        var reading = new Reading(new SipatCalendarRows([], []));

        var result = await Periods(reading, new(new DateOnly(2026, 12, 1), CalendarChoice.Everything, null, new PageRequest(0, PageRequest.MaximumLimit + 1)));

        Refused.With(result, "sipat.invalid_page", ErrorKind.Validation);
        Assert.Null(reading.Asked);
    }

    [Fact]
    public async Task What_the_calendar_hides_the_search_does_not_find_and_a_company_alone_does_not_show()
    {
        var rows = new SipatCalendarRows(
            [new(Boreal, "Boreal", null, true, null)],
            [Row(Boreal, "SIPAT Boreal", SipatEventStatus.Published, (2026, 12, 7), (2026, 12, 12)), Row(Boreal, "Reciclagem", SipatEventStatus.Draft, (2027, 1, 18), (2027, 1, 20))]);
        var (actor, nowhere, reading) = (FakeCurrentActor.Operator, new FakeTenantContext(null), new Reading(rows));

        var clients = (await new FindCalendarCompanies(actor, nowhere, reading).HandleAsync(new("boreal", new(Drafts: false, Demos: false)), default)).Value;
        var everyone = (await new FindCalendarCompanies(actor, nowhere, reading).HandleAsync(new("boreal", new(Drafts: true, Demos: true)), default)).Value;

        Assert.Equal((0, 1), (clients.Total, everyone.Total));
        Assert.True(reading.WithDrafts);

        // chosen by itself, a demonstration is shown; its drafts, only when the calendar shows drafts
        var alone = (await new GetCalendarCompany(actor, nowhere, reading).HandleAsync(new(Boreal, new(Drafts: false, Demos: false)), default)).Value;
        var whole = (await new GetCalendarCompany(actor, nowhere, reading).HandleAsync(new(Boreal, new(Drafts: true, Demos: false)), default)).Value;
        Assert.Equal(["SIPAT Boreal"], alone.Trainings.Select(training => training.Title));
        Assert.Equal(["SIPAT Boreal", "Reciclagem"], whole.Trainings.Select(training => training.Title));
    }

    [Fact]
    public async Task A_company_alone_is_on_the_calendar_until_the_day_it_closes_as_its_line_in_the_month_is()
    {
        var closes = new DateOnly(2027, 1, 6);
        var rows = new SipatCalendarRows(
            [new(Aurora, "Aurora", null, false, closes)],
            [
                Row(Aurora, "Integração", SipatEventStatus.Published, (2026, 12, 1), (2026, 12, 4)),
                Row(Aurora, "SIPAT 2026", SipatEventStatus.Published, (2026, 12, 7), (2026, 12, 19)),
                Row(Aurora, "Reciclagem", SipatEventStatus.Draft, (2027, 2, 1), (2027, 2, 6)),
            ]);
        var reading = new Reading(rows);

        var alone = (await new GetCalendarCompany(FakeCurrentActor.Operator, new FakeTenantContext(null), reading).HandleAsync(new(Aurora, new(Drafts: true, Demos: false)), default)).Value;
        var january = (await Periods(reading, new(new DateOnly(2027, 1, 1), CalendarChoice.Everything, null, new PageRequest(0, 100)))).Value;

        // the last training it has out carries the day, and no other: in January, where it is only open, it is still there
        Assert.Equal([("Integração", null), ("SIPAT 2026", closes), ("Reciclagem", null)], alone.Trainings.Select(training => (training.Title, training.CompanyOpenUntil)));
        Assert.Equal(closes, alone.Trainings[1].Until);
        Assert.Equal([new CalendarStretch(new DateOnly(2026, 12, 7), closes)], Assert.Single(january.Lines.Items).Period.Stretches);
    }

    [Fact]
    public async Task A_company_is_found_without_the_accents_of_its_name()
    {
        var reading = new Reading(new SipatCalendarRows([new(Aurora, "Dônima", null, false, null), new(Boreal, "Boreal", null, false, null)], []));

        var found = (await new FindCalendarCompanies(FakeCurrentActor.Operator, new FakeTenantContext(null), reading).HandleAsync(new(" donima ", CalendarChoice.Everything), default)).Value;

        Assert.Equal(("Dônima", 1), (Assert.Single(found.Companies).Name, found.Total));
    }

    private static Task<Result<SipatCalendarView>> Read(Reading reading, GetSipatCalendarQuery query) =>
        new GetSipatCalendar(FakeCurrentActor.Operator, new FakeTenantContext(null), reading, Clock).HandleAsync(query, default);

    private static Task<Result<CalendarPeriodsView>> Periods(Reading reading, GetCalendarPeriodsQuery query) =>
        new GetCalendarPeriods(FakeCurrentActor.Operator, new FakeTenantContext(null), reading, Clock).HandleAsync(query, default);

    private static CalendarTrainingRow Row(Guid company, string title, SipatEventStatus status, (int Year, int Month, int Day) starts, (int Year, int Month, int Day) ends, params CalendarDay[] days) => new(
        Guid.NewGuid(),
        company,
        title,
        status,
        new DateTimeOffset(starts.Year, starts.Month, starts.Day, 0, 0, 0, TimeSpan.Zero),
        new DateTimeOffset(ends.Year, ends.Month, ends.Day, 0, 0, 0, TimeSpan.Zero),
        days);

    /// <summary>What the database would answer, and what it was asked for: the months, the days, the companies with drafts or without.</summary>
    private sealed class Reading(SipatCalendarRows rows) : ISipatCalendarQueries
    {
        public CalendarSpan? Asked { get; private set; }

        public (DateOnly First, DateOnly Last)? Between { get; private set; }

        public bool? WithDrafts { get; private set; }

        public Task<SipatCalendarRows> ReadAsync(CalendarSpan span, CancellationToken cancellationToken)
        {
            Asked = span;
            return Task.FromResult(rows);
        }

        public Task<SipatCalendarRows> ReadBetweenAsync(DateOnly first, DateOnly last, CancellationToken cancellationToken)
        {
            Between = (first, last);
            return Task.FromResult(rows);
        }

        public Task<SipatCalendarRows> ReadCompanyAsync(Guid companyId, CancellationToken cancellationToken) => Task.FromResult(rows);

        public Task<IReadOnlyList<CalendarCompanyRow>> ListCompaniesAsync(bool withDrafts, CancellationToken cancellationToken)
        {
            WithDrafts = withDrafts;
            return Task.FromResult(rows.Companies);
        }
    }
}
