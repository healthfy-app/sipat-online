using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Domain.UnitTests.Sipats;

public sealed class CalendarSpanTests
{
    private static readonly DateOnly Today = new(2026, 12, 28);

    [Fact]
    public void With_nothing_asked_it_is_the_standard_months_from_this_one()
    {
        var span = CalendarSpan.Of(null, null, Today).Value;

        Assert.Equal((new DateOnly(2026, 12, 1), CalendarSpan.StandardMonths, new DateOnly(2027, 2, 28)), (span.From, span.Months, span.To));
    }

    [Fact]
    public void Any_day_of_a_month_asks_for_the_whole_month()
    {
        var span = CalendarSpan.Of(new DateOnly(2028, 2, 17), 1, Today).Value;

        Assert.Equal((new DateOnly(2028, 2, 1), new DateOnly(2028, 2, 29)), (span.From, span.To));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(CalendarSpan.MaximumMonths + 1)]
    public void Fewer_months_than_one_or_more_than_the_most_are_refused(int months) =>
        Assert.Equal(CalendarSpanErrors.MonthsInvalid, CalendarSpan.Of(null, months, Today).Error);

    [Theory]
    [InlineData(CalendarSpan.FirstYear - 1)]
    [InlineData(CalendarSpan.LastYear + 1)]
    public void A_month_outside_the_years_of_the_calendar_is_refused(int year) =>
        Assert.Equal(CalendarSpanErrors.FromInvalid, CalendarSpan.Of(new DateOnly(year, 6, 1), 12, Today).Error);

    [Theory]
    [InlineData("2026-11-20", "2026-11-30", false)]
    [InlineData("2026-11-20", "2026-12-01", true)]
    [InlineData("2027-02-28", "2027-03-15", true)]
    [InlineData("2027-03-01", "2027-03-15", false)]
    [InlineData("2026-01-01", "2028-01-01", true)]
    public void Touches_what_has_a_day_in_its_months(string first, string last, bool touches) =>
        Assert.Equal(touches, CalendarSpan.Of(null, null, Today).Value.Touches(DateOnly.Parse(first), DateOnly.Parse(last)));
}
