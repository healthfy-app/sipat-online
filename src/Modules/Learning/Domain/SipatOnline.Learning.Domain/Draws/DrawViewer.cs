namespace SipatOnline.Learning.Domain.Draws;

/// <summary>A participant looking at the draws: where they are, and each day they were given with its training and whether it is finished.</summary>
public sealed record DrawViewer(Guid PersonId, Guid? UnitId, string? UnitName, IReadOnlyList<(Guid SipatEventId, int? DayPosition, bool Done)> Days)
{
    /// <summary>Whether they were given a day of this training.</summary>
    public bool Takes(Guid sipatEventId) => Days.Any(day => day.SipatEventId == sipatEventId);

    /// <summary>Their days of a training that count for a draw held on this day of it (from 1), or for one on no day.</summary>
    public DrawDays DaysOf(Guid sipatEventId, int? heldOn)
    {
        var days = Days.Where(day => day.SipatEventId == sipatEventId && DrawDay.Counts(day.DayPosition, heldOn)).ToArray();
        return new DrawDays(days.Count(day => day.Done), days.Length);
    }

    /// <summary>
    /// Their place in a draw, whose <paramref name="entry"/> is theirs in its urn. While the draw waits there is no urn yet:
    /// they are told how it would be if it were drawn now.
    /// </summary>
    public DrawPlace PlaceIn(PrizeDraw draw, int? heldOn, DrawEntry? entry)
    {
        var days = DaysOf(draw.SipatEventId, heldOn);
        if (draw.Status != DrawStatus.Scheduled) return new DrawPlace(days.Done, days.Total, entry is not null, entry?.Chances ?? 0);
        return days.Meet(draw.Rule)
            ? new DrawPlace(days.Done, days.Total, true, days.Chances(draw.Chances))
            : new DrawPlace(days.Done, days.Total, false, 0);
    }

    /// <summary>
    /// The name of the unit they count for (<see cref="DrawEntry.UnitOf"/>), when the draw is by unit; <paramref name="units"/>
    /// are the names of the company's, for the one of an urn they were in before being moved.
    /// </summary>
    public string? UnitIn(PrizeDraw draw, DrawEntry? entry, IReadOnlyDictionary<Guid, string> units)
    {
        if (draw.Mode != DrawMode.Unit) return null;
        var unit = DrawEntry.UnitOf(entry, UnitId);
        return unit == UnitId ? UnitName : unit is { } before ? units.GetValueOrDefault(before) : null;
    }
}
