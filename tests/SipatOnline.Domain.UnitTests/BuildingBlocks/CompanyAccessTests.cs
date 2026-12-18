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

    [Fact]
    public void Ended_training_freezes_only_with_a_term()
    {
        var end = new DateTimeOffset(2027, 1, 12, 0, 0, 0, TimeSpan.Zero);
        Assert.True(new CompanyAccess(new DateOnly(2027, 2, 1)).Freezes(end, end));
        Assert.False(new CompanyAccess(new DateOnly(2027, 2, 1)).Freezes(end, end.AddTicks(-1)));
        Assert.False(CompanyAccess.Open.Freezes(end, end.AddDays(400)));
    }

    [Fact]
    public void A_training_may_end_on_the_day_after_the_last_open_day_at_utc_midnight()
    {
        var access = new CompanyAccess(new DateOnly(2027, 1, 15));
        Assert.True(access.AllowsEnd(new DateTimeOffset(2027, 1, 16, 0, 0, 0, TimeSpan.Zero)));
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
