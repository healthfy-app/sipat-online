using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Domain.UnitTests.Learning.Programs;

/// <summary>When a training is open, as its days and its limit date give it.</summary>
public sealed class TrainingPeriodTests
{
    private static readonly DateOnly Monday = new(2027, 3, 8);
    private static readonly ProgramDay[] Days = [On(Monday.AddDays(2)), On(null), On(Monday)];

    [Fact]
    public void It_goes_from_the_start_of_the_first_day_to_the_end_of_the_last_one() =>
        Assert.Equal(new TrainingPeriod(At(Monday), At(Monday.AddDays(3))), TrainingPeriod.Of(Days));

    [Theory]
    [InlineData(10, 11)]
    // a limit the days already passed gives nothing more
    [InlineData(1, 3)]
    public void A_limit_further_ahead_takes_it_there(int limit, int ends) =>
        Assert.Equal(new TrainingPeriod(At(Monday), At(Monday.AddDays(ends))), TrainingPeriod.Of(Days, Monday.AddDays(limit)));

    [Fact]
    public void While_no_day_has_a_date_there_is_none() => Assert.Null(TrainingPeriod.Of([On(null)], Monday));

    [Fact]
    public void Only_a_limit_before_the_last_day_is_refused()
    {
        Assert.Equal(ProgramDayErrors.LimitBeforeLastDay, TrainingPeriod.Refuse(Days, Monday.AddDays(1)));
        Assert.Null(TrainingPeriod.Refuse(Days, Monday.AddDays(2)));
        Assert.Null(TrainingPeriod.Refuse(Days, null));
        Assert.Null(TrainingPeriod.Refuse([On(null)], Monday));
    }

    private static ProgramDay On(DateOnly? date) => new(Guid.NewGuid(), "Dia", date, null, [], []);

    private static DateTimeOffset At(DateOnly date) => new(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}
