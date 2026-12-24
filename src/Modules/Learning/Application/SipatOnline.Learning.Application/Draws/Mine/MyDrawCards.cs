using SipatOnline.Learning.Application.Draws.Board;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Mine;

/// <summary>
/// The cards of a participant's list of draws, training by training: one for each draw of their urn and, for a training
/// with none to tell of, one that says it waits.
/// </summary>
/// <param name="company">What the whole company shares.</param>
/// <param name="viewer">Whose list it is.</param>
/// <param name="draws">The draws of their urn, by training.</param>
/// <param name="entries">Their own entries in the urns, by draw.</param>
internal sealed class MyDrawCards(
    CompanyDraws company, DrawViewer viewer, ILookup<Guid, DrawOutline> draws, IReadOnlyDictionary<Guid, DrawEntry> entries)
{
    public IEnumerable<MyDraw> Of(DrawTraining training)
    {
        var ofTraining = draws[training.Id].ToArray();
        var days = ofTraining.Any(outline => outline.Draw.IsScheduled) ? company.Days.GetValueOrDefault(training.Id) : null;
        var told = ofTraining.Select(outline => (Outline: outline, ScheduledAt: days is null ? null : outline.Draw.MomentOn(days)))
            .Where(item => item.Outline.Draw.IsTold(item.ScheduledAt))
            .ToArray();
        return told.Length == 0 ? [Waiting(training)] : told.Select(item => Card(training, item.Outline, days, item.ScheduledAt));
    }

    private MyDraw Waiting(DrawTraining training)
    {
        var (done, total) = viewer.DaysOf(training.Id, heldOn: null);
        return new MyDraw(training.Id, training.Title, training.EndsAt, done, total, MyDrawStage.Waiting, false, 0, null, false, null, null, null, [], null, 0, []);
    }

    private MyDraw Card(DrawTraining training, DrawOutline outline, IReadOnlyDictionary<Guid, DrawDay>? days, DateTimeOffset? scheduledAt)
    {
        var draw = outline.Draw;
        var day = days is not null && draw.DayId is { } dayId ? days.GetValueOrDefault(dayId) : null;
        var entry = entries.GetValueOrDefault(draw.Id);
        var place = viewer.PlaceIn(draw, day?.Number, entry);
        var winners = company.Winners.TryGetValue(draw.Id, out var byRound) ? DrawReading.WinnersOf(byRound, DrawEntry.UnitOf(entry, viewer.UnitId)) : [];
        var won = winners.FirstOrDefault(winner => winner.PersonId == viewer.PersonId);
        return new MyDraw(training.Id, training.Title, training.EndsAt, place.DaysDone, place.DaysTotal, StageOf(draw.Status), place.InUrn, place.Chances,
            viewer.UnitIn(draw, entry, company.UnitNames), won is not null, won?.Prize, won?.PrizeName, draw.PublishedAt, winners,
            draw.Status == DrawStatus.Scheduled ? null : draw.UrnCode, outline.UrnPeople, DrawPrizeView.Of(draw, DrawAddresses.Participants),
            draw.Id, draw.Name, day?.Number, scheduledAt);
    }

    private static MyDrawStage StageOf(DrawStatus status) => status switch
    {
        DrawStatus.Published => MyDrawStage.Published,
        DrawStatus.Running => MyDrawStage.Running,
        _ => MyDrawStage.Waiting,
    };
}
