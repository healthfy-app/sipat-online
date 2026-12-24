using SipatOnline.Learning.Application.Draws.Scheduling;
using SipatOnline.Learning.Application.Reports;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>A draw turned into what the screens show: names of the people and units, each round, the winners.</summary>
public sealed class DrawReading(IDrawDirectory directory, DrawSchedule schedule)
{
    public async Task<DrawView> ViewAsync(Guid tenantId, PrizeDraw draw, CancellationToken cancellationToken) =>
        (await ViewsAsync(tenantId, [draw], cancellationToken))[0];

    /// <summary>Several draws of the company at once: units, trainings, the people drawn and the days are read once for all of them.</summary>
    public async Task<IReadOnlyList<DrawView>> ViewsAsync(Guid tenantId, IReadOnlyList<PrizeDraw> draws, CancellationToken cancellationToken)
    {
        if (draws.Count == 0) return [];
        var units = await UnitNamesAsync(tenantId, cancellationToken);
        var titles = (await directory.TrainingsAsync(tenantId, cancellationToken)).ToDictionary(training => training.Id, training => training.Title);
        var people = await DrawnAsync(tenantId, draws, cancellationToken);
        var days = new Dictionary<Guid, IReadOnlyDictionary<Guid, DrawDay>>();
        foreach (var training in draws.Where(draw => draw.IsScheduled && draw.DayId is not null).Select(draw => draw.SipatEventId).Distinct())
            days[training] = await schedule.DaysAsync(training, cancellationToken);
        return draws.Select(draw => View(draw, units, titles.GetValueOrDefault(draw.SipatEventId) ?? string.Empty, people, days.GetValueOrDefault(draw.SipatEventId)))
            .ToArray();
    }

    private static DrawView View(PrizeDraw draw, IReadOnlyDictionary<Guid, string> units, string title, IReadOnlyDictionary<Guid, DrawPerson> people,
        IReadOnlyDictionary<Guid, DrawDay>? days)
    {
        var rounds = draw.Rounds().Select(round =>
        {
            var urn = draw.Urn(round);
            var outcome = draw.Outcome(round.Index);
            var absent = draw.Picks.Where(pick => pick.Round == round.Index && pick.Kind == DrawPickKind.Absent && pick.PersonId is not null)
                .Select(pick => people.TryGetValue(pick.PersonId!.Value, out var person) ? person.Name : DrawWords.Gone).ToArray();
            return new DrawRoundView(round.Index, round.Prize, draw.PrizeName(round.Prize), round.UnitId, NameOf(round.UnitId, units), urn.Count, urn.Sum(entry => entry.Chances),
                Winner(draw, outcome, round.Prize, people), outcome?.Kind == DrawPickKind.Skipped, absent);
        }).ToArray();
        var view = new DrawView(draw.Id, draw.SipatEventId, title, draw.Mode, draw.Rule, draw.Chances, draw.Prizes, draw.Status, draw.CreatedAt,
            draw.PublishedAt, draw.UnitIds.Select(unit => NameOf(unit, units) ?? string.Empty).ToArray(), draw.Entries.Count,
            draw.Entries.Sum(entry => entry.Chances), draw.Current()?.Index, rounds, DrawPrizeView.Of(draw, DrawAddresses.Administration),
            draw.UrnCode, draw.KeepsItsUrn(), draw.UnitIds, draw.Name);
        if (!draw.IsScheduled) return view;
        // a draw set ahead that is on no day yet has its hour, and no moment
        if (draw.DayId is not { } dayId || days is null) return view with { Time = DrawSchedule.Hour(draw.Time!.Value) };
        return view with { Day = days.GetValueOrDefault(dayId), Time = DrawSchedule.Hour(draw.Time!.Value), ScheduledAt = draw.MomentOn(days) };
    }

    /// <summary>A participant looking at the draws, with every day they were given; one of no training counts for no draw.</summary>
    public static DrawViewer ViewerOf(DrawPerson person, IEnumerable<LearningParticipantProgress> days) => new(person.PersonId, person.UnitId, person.UnitName,
        [.. days.Where(day => day.SipatEventId is not null).Select(day => (day.SipatEventId!.Value, day.DayPosition, day.IsCompleted))]);

    /// <summary>The winners of one unit's rounds (and of the one urn); all of them when no unit is given.</summary>
    public static IReadOnlyList<DrawWinner> WinnersOf(IReadOnlyList<(Guid? UnitId, DrawWinner Winner)> winners, Guid? unitId) =>
        winners.Where(item => unitId is null || item.UnitId is null || item.UnitId == unitId).Select(item => item.Winner).ToArray();

    /// <summary>Each winner of a draw with the unit of the round they won (null: the one urn), in the order they were drawn.</summary>
    public async Task<IReadOnlyList<(Guid? UnitId, DrawWinner Winner)>> WinnersByRoundAsync(Guid tenantId, PrizeDraw draw, CancellationToken cancellationToken) =>
        WinnersByRound(draw, await DrawnAsync(tenantId, [draw], cancellationToken));

    /// <summary>The same, with the people drawn already read (<see cref="DrawnAsync"/>).</summary>
    public static IReadOnlyList<(Guid? UnitId, DrawWinner Winner)> WinnersByRound(PrizeDraw draw, IReadOnlyDictionary<Guid, DrawPerson> people) =>
        draw.Rounds()
            .Select(round => (round.UnitId, Winner: Winner(draw, draw.Outcome(round.Index), round.Prize, people)))
            .Where(item => item.Winner is not null)
            .Select(item => (item.UnitId, item.Winner!))
            .ToArray();

    public async Task<IReadOnlyDictionary<Guid, string>> UnitNamesAsync(Guid tenantId, CancellationToken cancellationToken) =>
        (await directory.UnitsAsync(tenantId, cancellationToken)).ToDictionary(unit => unit.Id, unit => unit.Name);

    /// <summary>The people drawn in these draws (winners and absent ones), in one reading.</summary>
    public Task<IReadOnlyDictionary<Guid, DrawPerson>> DrawnAsync(Guid tenantId, IEnumerable<PrizeDraw> draws, CancellationToken cancellationToken) =>
        directory.PeopleAsync(tenantId, draws.SelectMany(draw => draw.Picks).Where(pick => pick.PersonId is not null).Select(pick => pick.PersonId!.Value).Distinct().ToArray(),
            cancellationToken);

    private static string? NameOf(Guid? unitId, IReadOnlyDictionary<Guid, string> units) =>
        unitId is { } unit && units.TryGetValue(unit, out var name) ? name : null;

    private static DrawWinner? Winner(PrizeDraw draw, DrawPick? outcome, int prize, IReadOnlyDictionary<Guid, DrawPerson> people)
    {
        if (outcome is not { Kind: DrawPickKind.Winner, PersonId: { } personId }) return null;
        var days = draw.Entries.FirstOrDefault(entry => entry.PersonId == personId)?.DaysDone ?? 0;
        return people.TryGetValue(personId, out var person)
            ? new DrawWinner(personId, person.Name, person.UnitName, person.SectorName, days, prize, draw.PrizeName(prize), person.Picture)
            : new DrawWinner(personId, DrawWords.Gone, null, null, days, prize, draw.PrizeName(prize));
    }
}
