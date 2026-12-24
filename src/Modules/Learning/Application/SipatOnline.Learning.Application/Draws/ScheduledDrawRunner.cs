using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// The platform draws each draw set ahead at its hour, nobody pressing a button: the urn is fixed then (the days up to the
/// draw's day), each round gets its winner from the system's secure randomness (a round with nobody left is skipped), and
/// the result is published, all kept in one go. A draw is taken by one runner only; one that fails half-way leaves nothing
/// behind and waits for the next turn. A company with the draw off, or a training not published, makes it wait (the store
/// leaves those out).
/// </summary>
public sealed class ScheduledDrawRunner(IScheduledDrawStore scheduled, DrawUrn urn, DrawSchedule schedule, AuditedChange changes, TimeProvider clock)
{
    /// <summary>
    /// Draws every draw set ahead whose hour came; answers how many were drawn and the moment of the next one that waits
    /// (null: none), for whoever calls to come back right at it. A draw on no day yet has no moment, and waits.
    /// </summary>
    public async Task<(int Drawn, DateTimeOffset? Next, IReadOnlyList<Exception> Failed)> RunDueAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var drawn = 0;
        List<Exception> failed = [];
        DateTimeOffset? next = null;
        foreach (var training in (await scheduled.ScheduledAsync(cancellationToken)).GroupBy(draw => draw.SipatEventId))
        {
            // what fails (a company with bad data, a lost connection) does not keep the others of the turn from their hour
            IReadOnlyDictionary<Guid, DrawDay> days;
            try { days = await schedule.DaysAsync(training.Key, cancellationToken); }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                failed.Add(new InvalidOperationException($"The days of the training {training.Key:D}, with draws set ahead, could not be read.", exception));
                continue;
            }

            foreach (var draw in training)
            {
                if (DrawSchedule.At(draw, days) is not { } at) continue;
                if (at > now)
                {
                    if (next is null || at < next) next = at;
                    continue;
                }

                try { if (await RunAsync(draw, days, cancellationToken)) drawn++; }
                catch (Exception exception) when (exception is not OperationCanceledException) { failed.Add(new InvalidOperationException($"Scheduled draw {draw.Id:D} failed.", exception)); }
            }
        }

        // the failures go back with the hour of the next one: a draw a few seconds away is not held back by another that failed
        return (drawn, next, failed);
    }

    /// <summary>One draw, whole or not at all; false when it no longer waits, or was put on a later hour, since the turn began.</summary>
    private async Task<bool> RunAsync(PrizeDraw due, IReadOnlyDictionary<Guid, DrawDay> days, CancellationToken cancellationToken)
    {
        var drawn = await changes.RunAsync(
            async token =>
            {
                if (await scheduled.HoldAsync(due.TenantId, due.Id, token) is not { } draw) return DrawErrors.Closed;
                if (DrawSchedule.At(draw, days) is not { } at || at > clock.GetUtcNow()) return DrawErrors.Closed;
                var result = Draw(draw, await EntriesAsync(draw, days[draw.DayId!.Value].Number, token));
                await scheduled.PublishAsync(result, token);
                return Result<PrizeDraw>.Success(result);
            },
            draw => new AuditRecord(DrawRules.Automatic, new TenantId(draw.TenantId), "learning.draw.drawn_on_time", "prize_draw", draw.Id.ToString("D"),
                draw.PublishedAt!.Value),
            cancellationToken);
        return drawn.IsSuccess;
    }

    private async Task<IReadOnlyList<DrawEntry>> EntriesAsync(PrizeDraw draw, int dayNumber, CancellationToken cancellationToken)
    {
        var scope = draw.UnitIds.Count == 0 ? PeopleScope.Everyone : PeopleScope.Of(draw.UnitIds);
        return DrawRules.Entries(await urn.OfAsync(new TenantId(draw.TenantId), draw.SipatEventId, scope, dayNumber, cancellationToken), draw.Rule, draw.Chances);
    }

    /// <summary>Every round, one after the other, and published.</summary>
    private PrizeDraw Draw(PrizeDraw draw, IReadOnlyList<DrawEntry> entries)
    {
        draw = draw with { Entries = entries, UrnCode = DrawRules.UrnCode(entries) };
        while (DrawRules.Current(draw) is { } round)
        {
            var now = clock.GetUtcNow();
            var pick = DrawTicket.Winner(draw, round, now, DrawRules.Automatic) ?? DrawTicket.Skip(draw, round, now, DrawRules.Automatic);
            draw = draw with { Picks = [.. draw.Picks, pick] };
        }

        return draw with { Status = DrawStatus.Published, PublishedAt = clock.GetUtcNow() };
    }
}
