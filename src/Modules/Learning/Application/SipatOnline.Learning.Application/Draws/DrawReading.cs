namespace SipatOnline.Learning.Application.Draws;

/// <summary>A draw turned into what the screens show: names of the people and units, each round, the winners.</summary>
public sealed class DrawReading(IDrawDirectory directory, DrawSchedule schedule)
{
    private const string Gone = "Pessoa desativada";

    public async Task<DrawView> ViewAsync(Guid tenantId, PrizeDraw draw, CancellationToken cancellationToken)
    {
        var units = await UnitNamesAsync(tenantId, cancellationToken);
        var title = (await directory.TrainingsAsync(tenantId, cancellationToken)).FirstOrDefault(training => training.Id == draw.SipatEventId)?.Title ?? string.Empty;
        var people = await DrawnAsync(tenantId, draw, cancellationToken);
        var rounds = DrawRules.Rounds(draw).Select(round =>
        {
            var urn = DrawRules.Urn(draw, round);
            var outcome = DrawRules.Outcome(draw, round.Index);
            var absent = draw.Picks.Where(pick => pick.Round == round.Index && pick.Kind == DrawPickKind.Absent && pick.PersonId is not null)
                .Select(pick => people.TryGetValue(pick.PersonId!.Value, out var person) ? person.Name : Gone).ToArray();
            return new DrawRoundView(round.Index, round.Prize, DrawRules.PrizeName(draw, round.Prize), round.UnitId, NameOf(round.UnitId, units), urn.Count, urn.Sum(entry => entry.Chances),
                Winner(draw, outcome, round.Prize, people), outcome?.Kind == DrawPickKind.Skipped, absent);
        }).ToArray();
        var view = new DrawView(draw.Id, draw.SipatEventId, title, draw.Mode, draw.Rule, draw.Chances, draw.Prizes, draw.Status, draw.CreatedAt,
            draw.PublishedAt, draw.UnitIds.Select(unit => NameOf(unit, units) ?? string.Empty).ToArray(), draw.Entries.Count,
            draw.Entries.Sum(entry => entry.Chances), DrawRules.Current(draw)?.Index, rounds, DrawRules.Prizes(draw, DrawRules.AdminPhotos),
            draw.UrnCode, DrawRules.UrnCode(draw.Entries) == draw.UrnCode, draw.UnitIds, draw.Name);
        if (!draw.IsScheduled) return view;
        // a draw set ahead that is on no day yet has its hour, and no moment
        if (draw.DayId is not { } dayId) return view with { Time = DrawSchedule.Hour(draw.Time!.Value) };
        var days = await schedule.DaysAsync(draw.SipatEventId, cancellationToken);
        return view with { Day = days.GetValueOrDefault(dayId), Time = DrawSchedule.Hour(draw.Time!.Value), ScheduledAt = DrawSchedule.At(draw, days) };
    }

    /// <summary>The winners of a draw, in the order they were drawn; of one unit's rounds only, when given.</summary>
    public async Task<IReadOnlyList<DrawWinner>> WinnersAsync(Guid tenantId, PrizeDraw draw, Guid? unitId, CancellationToken cancellationToken) =>
        (await WinnersByRoundAsync(tenantId, draw, cancellationToken))
            .Where(item => unitId is null || item.UnitId is null || item.UnitId == unitId)
            .Select(item => item.Winner).ToArray();

    /// <summary>Each winner of a draw with the unit of the round they won (null: the one urn), in the order they were drawn.</summary>
    public async Task<IReadOnlyList<(Guid? UnitId, DrawWinner Winner)>> WinnersByRoundAsync(Guid tenantId, PrizeDraw draw, CancellationToken cancellationToken)
    {
        var people = await DrawnAsync(tenantId, draw, cancellationToken);
        return DrawRules.Rounds(draw)
            .Select(round => (round.UnitId, Winner: Winner(draw, DrawRules.Outcome(draw, round.Index), round.Prize, people)))
            .Where(item => item.Winner is not null)
            .Select(item => (item.UnitId, item.Winner!))
            .ToArray();
    }

    public async Task<IReadOnlyDictionary<Guid, string>> UnitNamesAsync(Guid tenantId, CancellationToken cancellationToken) =>
        (await directory.UnitsAsync(tenantId, cancellationToken)).ToDictionary(unit => unit.Id, unit => unit.Name);

    private static string? NameOf(Guid? unitId, IReadOnlyDictionary<Guid, string> units) =>
        unitId is { } unit && units.TryGetValue(unit, out var name) ? name : null;

    private Task<IReadOnlyDictionary<Guid, DrawPerson>> DrawnAsync(Guid tenantId, PrizeDraw draw, CancellationToken cancellationToken) =>
        directory.PeopleAsync(tenantId, draw.Picks.Where(pick => pick.PersonId is not null).Select(pick => pick.PersonId!.Value).Distinct().ToArray(),
            cancellationToken);

    private static DrawWinner? Winner(PrizeDraw draw, DrawPick? outcome, int prize, IReadOnlyDictionary<Guid, DrawPerson> people)
    {
        if (outcome is not { Kind: DrawPickKind.Winner, PersonId: { } personId }) return null;
        var days = draw.Entries.FirstOrDefault(entry => entry.PersonId == personId)?.DaysDone ?? 0;
        return people.TryGetValue(personId, out var person)
            ? new DrawWinner(personId, person.Name, person.UnitName, person.SectorName, days, prize, DrawRules.PrizeName(draw, prize), person.Picture)
            : new DrawWinner(personId, Gone, null, null, days, prize, DrawRules.PrizeName(draw, prize));
    }
}
