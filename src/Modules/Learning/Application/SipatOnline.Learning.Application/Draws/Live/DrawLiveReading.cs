using SipatOnline.Learning.Application.Draws.Board;
using SipatOnline.Learning.Application.Draws.Scheduling;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Live;

/// <summary>
/// What the draw's screen shows, read for a whole company watching at the same time: the draw is read once and kept for a
/// moment (a second while it waits or runs, so every screen learns of the result soon; a minute once it is settled, as it no
/// longer changes), and each one asking gets it with the server's clock of that instant.
/// </summary>
public sealed class DrawLiveReading(IDrawStore store, IDrawDirectory directory, DrawSchedule schedule, DrawReading reading, IShortMemory memory, TimeProvider clock)
{
    /// <summary>
    /// The seconds between a draw being published and its screens starting to show the winners: time for every screen to
    /// learn of it, so all of them show each winner at the same moment.
    /// </summary>
    private const int RevealSeconds = 7;

    /// <summary>How long a draw is kept, in milliseconds: while it may still change, and once it no longer does.</summary>
    public const int MovingMilliseconds = 1_000, SettledMilliseconds = 60_000;

    /// <summary>The draw of the company with what every screen shows; null when there is none, or the company has the draw off.</summary>
    public Task<DrawBoard?> BoardAsync(Guid tenantId, Guid drawId, CancellationToken cancellationToken) =>
        memory.KeptAsync($"draw-board:{tenantId:N}:{drawId:N}",
            board => board?.Draw.Status is DrawStatus.Published or DrawStatus.Cancelled ? SettledMilliseconds : MovingMilliseconds,
            token => ReadAsync(tenantId, drawId, token), cancellationToken);

    /// <summary>
    /// The screen of a draw at this instant, with the prizes' photos under <paramref name="photos"/>. In a draw by unit, a
    /// participant (<paramref name="unitId"/>, the one they count for) sees their own urn only; who manages (no unit) sees every urn.
    /// </summary>
    public DrawLive Show(DrawBoard board, string photos, Guid? unitId)
    {
        var draw = board.Draw;
        var own = draw.Mode == DrawMode.Unit && unitId is not null;
        return new DrawLive(draw.Id, draw.SipatEventId, board.TrainingTitle, draw.Name, draw.Status, draw.Mode, draw.Rule, draw.Chances, clock.GetUtcNow(),
            board.DayNumber, board.ScheduledAt, draw.PublishedAt?.AddSeconds(RevealSeconds),
            own ? draw.Entries.Count(entry => entry.UnitId == unitId) : draw.Entries.Count,
            draw.UrnCode.Length == 0 ? null : draw.UrnCode,
            DrawPrizeView.Of(draw, photos),
            board.Winners.Where(item => !own || item.UnitId == unitId).Select(item => item.Winner).ToArray(),
            own ? board.UnitFaces.GetValueOrDefault(unitId!.Value) ?? [] : board.Faces);
    }

    private async Task<DrawBoard?> ReadAsync(Guid tenantId, Guid drawId, CancellationToken cancellationToken)
    {
        if (!await directory.IsOnAsync(tenantId, cancellationToken) || await store.FindAsync(tenantId, drawId, cancellationToken) is not { } draw) return null;
        var title = (await directory.TrainingsAsync(tenantId, cancellationToken)).FirstOrDefault(training => training.Id == draw.SipatEventId)?.Title ?? string.Empty;
        // a draw made by hand, or set ahead and on no day yet, has no day and no moment
        var days = draw.DayId is null ? null : await schedule.DaysAsync(draw.SipatEventId, cancellationToken);
        var units = draw.Mode == DrawMode.Unit ? await reading.UnitNamesAsync(tenantId, cancellationToken) : new Dictionary<Guid, string>();
        var board = new DrawBoard(draw, title, days is not null && days.TryGetValue(draw.DayId!.Value, out var day) ? day.Number : null,
            days is null ? null : draw.MomentOn(days), units, [], [], new Dictionary<Guid, IReadOnlyList<DrawFace>>());
        if (draw.Status != DrawStatus.Published) return board;

        var winners = await reading.WinnersByRoundAsync(tenantId, draw, cancellationToken);
        var won = winners.Select(item => item.Winner.PersonId).ToHashSet();
        var people = (await directory.PeopleAsync(tenantId, draw.Entries.Select(entry => entry.PersonId).ToArray(), cancellationToken)).Values.ToArray();
        // each one in the urn of the unit they were of when the draw started
        var unitOf = draw.Entries.ToDictionary(entry => entry.PersonId, entry => entry.UnitId);
        var unitFaces = draw.Mode == DrawMode.Unit
            ? draw.UnitIds.Distinct().ToDictionary(unit => unit, unit => DrawFaces.Of(draw.Id, people.Where(person => unitOf[person.PersonId] == unit).ToArray(), won))
            : new Dictionary<Guid, IReadOnlyList<DrawFace>>();
        return board with { Winners = winners, Faces = DrawFaces.Of(draw.Id, people, won), UnitFaces = unitFaces };
    }
}
