using SipatOnline.Learning.Application.Reports;
using SipatOnline.Learning.Domain.Progress;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Learning.Infrastructure.Reports;

/// <summary>
/// The rows of the participation pages, put together from what was read: one per day given to a person. A day whose
/// person is gone, or whose current version is not published or has no video that counts, has no row.
/// </summary>
internal sealed class ParticipationRows
{
    /// <summary>The totals of someone who opened no video of the day.</summary>
    private static readonly WatchedTotals NothingWatched = new();

    public required IReadOnlyDictionary<Guid, Track> Tracks { get; init; }

    /// <summary>The videos that count of each published version.</summary>
    public required IReadOnlyDictionary<Guid, CountedLessons> Lessons { get; init; }

    public required IReadOnlyDictionary<Guid, Person> People { get; init; }

    public required IReadOnlyDictionary<Guid, Training> Trainings { get; init; }

    public required IReadOnlyDictionary<(Guid ParticipantId, Guid RevisionId), WatchedTotals> Watched { get; init; }

    /// <summary>The rows of these days, by the person's name and then by the day's.</summary>
    public IReadOnlyList<LearningParticipantProgress> Of(IEnumerable<Assignment> assignments)
    {
        // each name is put in its place once, not once for every day of every person
        var people = Places(People.Values.OrderBy(person => person.DisplayName).Select(person => person.Id));
        var days = Places(Tracks.Values.OrderBy(track => track.Title).Select(track => track.Id));
        return assignments.OrderBy(given => people.GetValueOrDefault(given.ParticipantId)).ThenBy(given => days.GetValueOrDefault(given.TrackId))
            .Select(RowOf).OfType<LearningParticipantProgress>().ToArray();
    }

    private static Dictionary<Guid, int> Places(IEnumerable<Guid> inOrder) =>
        inOrder.Select((id, place) => (id, place)).ToDictionary(item => item.id, item => item.place);

    private LearningParticipantProgress? RowOf(Assignment assignment)
    {
        if (!People.TryGetValue(assignment.ParticipantId, out var person) ||
            !Tracks.TryGetValue(assignment.TrackId, out var track) ||
            track.CurrentRevisionId is not { } revisionId ||
            !Lessons.TryGetValue(revisionId, out var lessons))
        {
            return null;
        }

        var totals = Watched.GetValueOrDefault((assignment.ParticipantId, revisionId), NothingWatched);
        var done = DayProgress.IsDone(lessons.Count, totals.Completed);
        var training = Trainings.GetValueOrDefault(track.SipatEventId);
        return new LearningParticipantProgress(
            assignment.ParticipantId,
            person.EmployeeIdentifier,
            person.DisplayName,
            assignment.TrackId,
            track.Title,
            assignment.AssignedAt,
            lessons.Count,
            totals.Completed,
            DayProgress.Percentage(lessons.Count, totals.Completed, lessons.Duration, totals.Watched),
            done,
            totals.Watched,
            done ? totals.LastCompletedAt : null,
            totals.LastAccessedAt,
            track.SipatEventId,
            training?.Title,
            training?.StartsAt,
            training?.EndsAt,
            training?.Status.ToString(),
            track.DayPosition,
            track.OpensOn);
    }

    /// <summary>A day given to a person.</summary>
    public sealed record Assignment(Guid ParticipantId, Guid TrackId, DateTimeOffset AssignedAt);

    /// <summary>The day itself, the training it is of and the version in use.</summary>
    public sealed record Track(Guid Id, string Title, Guid SipatEventId, Guid? CurrentRevisionId, int? DayPosition, DateOnly? OpensOn);

    public sealed record Person(Guid Id, string EmployeeIdentifier, string DisplayName);

    public sealed record Training(Guid Id, string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt, SipatEventStatus Status);

    /// <summary>How many videos of a version count, and how long they are together: added up by the database.</summary>
    public sealed record CountedLessons
    {
        public Guid RevisionId { get; init; }

        public int Count { get; init; }

        public long Duration { get; init; }
    }
}
