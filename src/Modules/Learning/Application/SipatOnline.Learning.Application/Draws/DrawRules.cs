namespace SipatOnline.Learning.Application.Draws;

/// <summary>The rules of the draw, apart from where it is kept: who goes into the urn, with how many chances, the rounds, and the pick.</summary>
public static class DrawRules
{
    public const int MaxPrizes = 10;

    /// <summary>Whether someone with these days of the training goes into the urn. Who was given no day is never in it.</summary>
    public static bool Eligible(int daysDone, int daysTotal, DrawRule rule) => daysTotal > 0 && rule switch
    {
        DrawRule.Completed => daysDone >= daysTotal,
        DrawRule.Half => daysDone > 0 && daysDone * 2 >= daysTotal,
        _ => true,
    };

    public static int Weight(int daysDone, DrawChances chances) => chances == DrawChances.PerDay ? Math.Max(1, daysDone) : 1;

    /// <summary>Every prize to draw, in order: per unit, each unit's prizes one after the other; for the company, the prizes of the one urn.</summary>
    public static IReadOnlyList<DrawRound> Rounds(PrizeDraw draw)
    {
        var units = draw.Mode == DrawMode.Unit ? draw.UnitIds.Select(unit => (Guid?)unit).ToArray() : [null];
        return units.SelectMany(unit => Enumerable.Range(1, draw.Prizes).Select(prize => (unit, prize)))
            .Select((round, index) => new DrawRound(index, round.prize, round.unit)).ToArray();
    }

    /// <summary>Who can still be drawn in a round: of its urn, and not drawn before (a winner or an absent one).</summary>
    public static IReadOnlyList<DrawEntry> Urn(PrizeDraw draw, DrawRound round)
    {
        var drawn = draw.Picks.Where(pick => pick.PersonId is not null).Select(pick => pick.PersonId!.Value).ToHashSet();
        return draw.Entries.Where(entry => (round.UnitId is null || entry.UnitId == round.UnitId) && !drawn.Contains(entry.PersonId)).ToArray();
    }

    /// <summary>
    /// What the round ended with: its winner, or the skip; null while it is open. A winner said to be absent opens the
    /// round again, for someone else to be drawn.
    /// </summary>
    public static DrawPick? Outcome(PrizeDraw draw, int round) =>
        draw.Picks.Where(pick => pick.Round == round).OrderBy(pick => pick.Order).LastOrDefault() is { Kind: not DrawPickKind.Absent } last ? last : null;

    /// <summary>The first round still open; null when every one has its winner or was skipped.</summary>
    public static DrawRound? Current(PrizeDraw draw) => Rounds(draw).FirstOrDefault(round => Outcome(draw, round.Index) is null);

    /// <summary>The person a ticket falls on: each one holds as many tickets as their chances, one after the other.</summary>
    public static DrawEntry Choose(IReadOnlyList<DrawEntry> urn, int ticket)
    {
        foreach (var entry in urn)
        {
            if (ticket < entry.Chances) return entry;
            ticket -= entry.Chances;
        }

        return urn[^1];
    }
}
