using SipatOnline.Learning.Application.Reports;

namespace SipatOnline.Learning.Endpoints.Reports;

/// <summary>
/// The participation as the screens read it: each person and each day written once, and the rows as columns that point at
/// them. Row by row, a large company's answer repeats every name and every title for each day of each person: written this
/// way it is eight times smaller, and an ordinary computer reads it without stopping.
/// </summary>
public sealed record ParticipationTable(
    IReadOnlyList<ParticipationTable.Person> People, IReadOnlyList<ParticipationTable.Day> Days, ParticipationTable.Columns Rows)
{
    public static ParticipationTable Of(IReadOnlyList<LearningParticipantProgress> rows)
    {
        var people = rows.DistinctBy(row => row.ParticipantId).ToArray();
        var days = rows.DistinctBy(row => row.TrackId).ToArray();
        var personAt = PlaceOf(people.Select(row => row.ParticipantId));
        var dayAt = PlaceOf(days.Select(row => row.TrackId));
        return new ParticipationTable(
            [.. people.Select(row => new Person(row.ParticipantId, row.LoginIdentifier, row.DisplayName))],
            [.. days.Select(DayOf)],
            new Columns
            {
                Person = Column(rows, row => personAt[row.ParticipantId]),
                Day = Column(rows, row => dayAt[row.TrackId]),
                AssignedAt = Column(rows, row => ToTheSecond(row.AssignedAt)),
                CompletedLessonCount = Column(rows, row => row.CompletedLessonCount),
                ProgressPercentage = Column(rows, row => row.ProgressPercentage),
                IsCompleted = Column(rows, row => row.IsCompleted),
                WatchedMilliseconds = Column(rows, row => row.WatchedMilliseconds),
                CompletedAt = Column(rows, row => ToTheSecond(row.CompletedAt)),
                LastAccessedAt = Column(rows, row => ToTheSecond(row.LastAccessedAt))
            });
    }

    private static Day DayOf(LearningParticipantProgress row) => new(
        row.TrackId, row.TrackTitle, row.LessonCount, row.SipatEventId, row.SipatTitle, row.SipatStartsAt, row.SipatEndsAt,
        row.SipatStatus, row.DayPosition, row.OpensOn);

    private static Dictionary<Guid, int> PlaceOf(IEnumerable<Guid> ids) =>
        ids.Select((id, place) => (id, place)).ToDictionary(item => item.id, item => item.place);

    private static T[] Column<T>(IReadOnlyList<LearningParticipantProgress> rows, Func<LearningParticipantProgress, T> value) =>
        [.. rows.Select(value)];

    /// <summary>No screen shows less than a minute, and the fractions, which never repeat, are almost half of what a date weighs on the way.</summary>
    private static DateTimeOffset ToTheSecond(DateTimeOffset moment) => moment.AddTicks(-(moment.Ticks % TimeSpan.TicksPerSecond));

    private static DateTimeOffset? ToTheSecond(DateTimeOffset? moment) => moment is { } at ? ToTheSecond(at) : null;

    public sealed record Person(Guid ParticipantId, string LoginIdentifier, string DisplayName);

    /// <summary>What is the same in every row of the day: the day itself and the training it is of.</summary>
    public sealed record Day(
        Guid TrackId,
        string TrackTitle,
        int LessonCount,
        Guid? SipatEventId,
        string? SipatTitle,
        DateTimeOffset? SipatStartsAt,
        DateTimeOffset? SipatEndsAt,
        string? SipatStatus,
        int? DayPosition,
        DateOnly? OpensOn);

    /// <summary>One value of each per row, in the order of the rows; the person and the day are places in the lists above.</summary>
    public sealed record Columns
    {
        public required IReadOnlyList<int> Person { get; init; }

        public required IReadOnlyList<int> Day { get; init; }

        public required IReadOnlyList<DateTimeOffset> AssignedAt { get; init; }

        public required IReadOnlyList<int> CompletedLessonCount { get; init; }

        public required IReadOnlyList<int> ProgressPercentage { get; init; }

        public required IReadOnlyList<bool> IsCompleted { get; init; }

        public required IReadOnlyList<long> WatchedMilliseconds { get; init; }

        public required IReadOnlyList<DateTimeOffset?> CompletedAt { get; init; }

        public required IReadOnlyList<DateTimeOffset?> LastAccessedAt { get; init; }
    }
}
