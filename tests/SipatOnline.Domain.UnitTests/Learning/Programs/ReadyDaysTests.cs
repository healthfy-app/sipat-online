using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Domain.UnitTests.Learning.Programs;

public sealed class ReadyDaysTests
{
    private static readonly DateOnly Friday = new(2027, 3, 12);

    [Fact]
    public void The_days_go_one_after_the_other_and_skip_the_weekend_when_asked()
    {
        ProgramDay[] days = [.. Enumerable.Range(1, 3).Select(place => new ProgramDay(Guid.NewGuid(), ProgramDayNames.Unnamed(place), null, null, [], []))];

        Assert.Equal([Friday, Friday.AddDays(1), Friday.AddDays(2)], Dates(ReadyDays.Dated(days, Friday, weekdaysOnly: false)));
        Assert.Equal([Friday, Friday.AddDays(3), Friday.AddDays(4)], Dates(ReadyDays.Dated(days, Friday, weekdaysOnly: true)));
        Assert.Equal(Friday.AddDays(3), ReadyDays.Dated(days, Friday.AddDays(1), weekdaysOnly: true)[0].Date);
    }

    private static IEnumerable<DateOnly> Dates(IReadOnlyList<ProgramDay> days) => days.Select(day => day.Date!.Value);
}
