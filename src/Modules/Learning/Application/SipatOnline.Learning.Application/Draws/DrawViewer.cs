using SipatOnline.Learning.Application.Reports;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>A participant looking at the draws: where they are, and each day they were given with its training and whether it is finished.</summary>
public sealed record DrawViewer(Guid PersonId, Guid? UnitId, string? UnitName, IReadOnlyList<(Guid SipatEventId, int? DayPosition, bool Done)> Days)
{
    /// <param name="person">Who looks.</param>
    /// <param name="days">Every day they were given; one of no training counts for no draw.</param>
    public static DrawViewer Of(DrawPerson person, IEnumerable<LearningParticipantProgress> days) => new(person.PersonId, person.UnitId, person.UnitName,
        [.. days.Where(day => day.SipatEventId is not null).Select(day => (day.SipatEventId!.Value, day.DayPosition, day.IsCompleted))]);

    /// <summary>Whether they were given a day of this training.</summary>
    public bool Takes(Guid sipatEventId) => Days.Any(day => day.SipatEventId == sipatEventId);

    /// <summary>Their days of a training that count for a draw held on this day of it (from 1), or for one on no day.</summary>
    public (int Done, int Total) DaysOf(Guid sipatEventId, int? heldOn)
    {
        var days = Days.Where(day => day.SipatEventId == sipatEventId && DrawRules.Counts(day.DayPosition, heldOn)).ToArray();
        return (days.Count(day => day.Done), days.Length);
    }

    /// <summary>
    /// Their place in a draw, whose <paramref name="entry"/> is theirs in its urn. While the draw waits there is no urn yet:
    /// they are told how it would be if it were drawn now.
    /// </summary>
    public DrawPlace PlaceIn(PrizeDraw draw, int? heldOn, DrawEntry? entry)
    {
        var (done, total) = DaysOf(draw.SipatEventId, heldOn);
        if (draw.Status != DrawStatus.Scheduled) return new DrawPlace(done, total, entry is not null, entry?.Chances ?? 0);
        return DrawRules.Eligible(done, total, draw.Rule)
            ? new DrawPlace(done, total, true, DrawRules.Weight(done, draw.Chances))
            : new DrawPlace(done, total, false, 0);
    }

    /// <summary>The unit they are drawn in, when the draw is by unit.</summary>
    public string? UnitIn(PrizeDraw draw) => draw.Mode == DrawMode.Unit ? UnitName : null;
}
