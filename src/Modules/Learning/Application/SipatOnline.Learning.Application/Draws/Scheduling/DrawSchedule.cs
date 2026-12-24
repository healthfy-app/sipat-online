using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Scheduling;

/// <summary>The days of a training as they are now, and when a draw set ahead on one of them happens: its date at its hour, in Brasília.</summary>
public sealed class DrawSchedule(IProgramTrainings trainings, DayBoard board)
{
    /// <summary>None when the training is gone.</summary>
    public async Task<IReadOnlyDictionary<Guid, DrawDay>> DaysAsync(Guid sipatEventId, CancellationToken cancellationToken)
    {
        if (await trainings.CourseOfAsync(sipatEventId, cancellationToken) is not { } course) return new Dictionary<Guid, DrawDay>();
        return (await board.ReadAsync(course, cancellationToken))
            .Select((day, index) => new DrawDay(day.Id, index + 1, day.Title, day.Date))
            .ToDictionary(day => day.Id);
    }

    public static string Hour(TimeOnly time) => time.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
}
