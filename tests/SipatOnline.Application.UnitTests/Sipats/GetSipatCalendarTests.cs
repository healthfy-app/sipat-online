using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Application.Calendar;
using SipatOnline.Sipats.Domain.Calendar;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Application.UnitTests.Sipats;

public sealed class GetSipatCalendarTests
{
    private static readonly Guid Aurora = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid Boreal = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");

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
        Assert.Equal((2, 0), (day.InTraining.Held.Count, day.InTraining.OnlyOpen));
        var later = (await new GetCalendarDay(actor, nowhere, reading).HandleAsync(new(monday.AddDays(10), new(Drafts: true, Demos: true)), default)).Value;
        Assert.Equal((0, 1), (later.InTraining.Held.Count, later.InTraining.OnlyOpen));
    }

    [Fact]
    public async Task A_company_is_found_without_the_accents_of_its_name()
    {
        var reading = new Reading(new SipatCalendarRows([new(Aurora, "Dônima", null, false, null), new(Boreal, "Boreal", null, false, null)], []));

        var found = (await new FindCalendarCompanies(FakeCurrentActor.Operator, new FakeTenantContext(null), reading).HandleAsync(new(" donima "), default)).Value;

        Assert.Equal(("Dônima", 1), (Assert.Single(found.Companies).Name, found.Total));
    }

    private static Task<Result<SipatCalendarView>> Read(Reading reading, GetSipatCalendarQuery query) =>
        new GetSipatCalendar(FakeCurrentActor.Operator, new FakeTenantContext(null), reading, Clock).HandleAsync(query, default);

    private static CalendarTrainingRow Row(Guid company, string title, SipatEventStatus status, (int Year, int Month, int Day) starts, (int Year, int Month, int Day) ends, params CalendarDay[] days) => new(
        Guid.NewGuid(),
        company,
        title,
        status,
        new DateTimeOffset(starts.Year, starts.Month, starts.Day, 0, 0, 0, TimeSpan.Zero),
        new DateTimeOffset(ends.Year, ends.Month, ends.Day, 0, 0, 0, TimeSpan.Zero),
        days);

    /// <summary>What the database would answer, and the months it was asked for.</summary>
    private sealed class Reading(SipatCalendarRows rows) : ISipatCalendarQueries
    {
        public CalendarSpan? Asked { get; private set; }

        public Task<SipatCalendarRows> ReadAsync(CalendarSpan span, CancellationToken cancellationToken)
        {
            Asked = span;
            return Task.FromResult(rows);
        }

        public Task<SipatCalendarRows> ReadCompanyAsync(Guid companyId, CancellationToken cancellationToken) => Task.FromResult(rows);

        public Task<IReadOnlyList<CalendarCompanyRow>> ListCompaniesAsync(CancellationToken cancellationToken) => Task.FromResult(rows.Companies);
    }
}
