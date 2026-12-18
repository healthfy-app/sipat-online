using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Domain.UnitTests.BuildingBlocks;

public sealed class CompanyAccessTests
{
    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Fact]
    public void Open_until_the_last_day_inclusive() =>
        Assert.False(new CompanyAccess(new DateOnly(2027, 1, 15)).IsClosed(new DateOnly(2027, 1, 15)));

    [Fact]
    public void Closed_the_day_after() =>
        Assert.True(new CompanyAccess(new DateOnly(2027, 1, 15)).IsClosed(new DateOnly(2027, 1, 16)));

    [Fact] public void No_term_never_closes() => Assert.False(CompanyAccess.Open.IsClosed(new DateOnly(2099, 1, 1)));

    [Fact]
    public void Has_a_term_only_when_it_has_a_date()
    {
        Assert.True(new CompanyAccess(new DateOnly(2027, 1, 15)).HasTerm);
        Assert.False(CompanyAccess.Open.HasTerm);
    }

    [Fact]
    public void First_term_is_thirty_days() =>
        Assert.Equal(new DateOnly(2027, 2, 14), CompanyAccess.FirstUntil(new DateOnly(2027, 1, 15)));

    [Fact]
    public void Renewal_of_a_closed_company_counts_from_today() =>
        Assert.Equal(new DateOnly(2027, 4, 1), CompanyAccess.RenewedUntil(new DateOnly(2027, 1, 15), new DateOnly(2027, 3, 2)));

    [Fact]
    public void Renewal_of_an_open_company_adds_to_its_date() =>
        Assert.Equal(new DateOnly(2027, 2, 14), CompanyAccess.RenewedUntil(new DateOnly(2027, 1, 15), new DateOnly(2027, 1, 10)));

    [Fact]
    public void Renewal_without_term_counts_from_today() =>
        Assert.Equal(new DateOnly(2027, 2, 9), CompanyAccess.RenewedUntil(null, new DateOnly(2027, 1, 10)));

    // the panel saves a training whose last day is the 11th as ending at the UTC midnight of the 12th: 21:00 of the 11th in Brasília
    private static readonly DateTimeOffset EndsAfterThe11th = new(2027, 1, 12, 0, 0, 0, TimeSpan.Zero);

    private static DateTimeOffset InBrasilia(int day, int hour, int minute) => new(2027, 1, day, hour, minute, 0, Brasilia.Offset);

    [Fact]
    public void The_last_day_of_a_training_is_the_brasilia_day_before_its_end()
    {
        Assert.Equal(new DateOnly(2027, 1, 11), CompanyAccess.LastDay(EndsAfterThe11th));
        Assert.Equal(new DateOnly(2027, 1, 11), CompanyAccess.LastDay(InBrasilia(12, 0, 0)));
    }

    [Theory]
    [InlineData(20, 59)]
    [InlineData(21, 0)]
    [InlineData(23, 59)]
    public void Ended_training_is_not_frozen_on_its_last_day_in_brasilia(int hour, int minute) =>
        Assert.False(new CompanyAccess(new DateOnly(2027, 2, 1)).Freezes(EndsAfterThe11th, InBrasilia(11, hour, minute)));

    [Fact]
    public void Ended_training_freezes_at_brasilia_midnight_only_with_a_term()
    {
        Assert.True(new CompanyAccess(new DateOnly(2027, 2, 1)).Freezes(EndsAfterThe11th, InBrasilia(12, 0, 0)));
        Assert.False(new CompanyAccess(new DateOnly(2027, 2, 1)).Freezes(EndsAfterThe11th, InBrasilia(12, 0, 0).AddTicks(-1)));
        Assert.False(CompanyAccess.Open.Freezes(EndsAfterThe11th, EndsAfterThe11th.AddDays(400)));
    }

    [Fact]
    public void Ended_by_is_the_brasilia_midnight_that_began_today()
    {
        Assert.Equal(InBrasilia(11, 0, 0), CompanyAccess.EndedBy(InBrasilia(11, 23, 59)));
        Assert.Equal(InBrasilia(12, 0, 0), CompanyAccess.EndedBy(InBrasilia(12, 0, 0)));
        Assert.Equal(TimeSpan.Zero, CompanyAccess.EndedBy(InBrasilia(12, 0, 0)).Offset);
    }

    [Fact]
    public void A_training_may_end_at_the_brasilia_midnight_after_the_last_open_day()
    {
        var access = new CompanyAccess(new DateOnly(2027, 1, 15));
        // the panel's end for a last day on the 15th, and the Brasília midnight after it
        Assert.True(access.AllowsEnd(new DateTimeOffset(2027, 1, 16, 0, 0, 0, TimeSpan.Zero)));
        Assert.True(access.AllowsEnd(InBrasilia(16, 0, 0)));
        Assert.False(access.AllowsEnd(InBrasilia(16, 0, 0).AddTicks(1)));
        Assert.False(access.AllowsEnd(new DateTimeOffset(2027, 1, 17, 0, 0, 0, TimeSpan.Zero)));
        Assert.True(CompanyAccess.Open.AllowsEnd(DateTimeOffset.MaxValue));
    }

    [Fact]
    public void Brasilia_today_turns_at_three_utc()
    {
        Assert.Equal(new DateOnly(2027, 1, 15), Brasilia.Today(new FixedClock(new DateTimeOffset(2027, 1, 16, 2, 59, 0, TimeSpan.Zero))));
        Assert.Equal(new DateOnly(2027, 1, 16), Brasilia.Today(new FixedClock(new DateTimeOffset(2027, 1, 16, 3, 0, 0, TimeSpan.Zero))));
    }
}
