using System.Security.Cryptography;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// The platform draws each draw set ahead at its hour, nobody pressing a button: the urn is fixed then (the days up to the
/// draw's day), each round gets its winner from the system's secure randomness (a round with nobody left is skipped), and
/// the result is published at once. A draw is taken by one runner only; one that stops half-way stays running, for whoever
/// manages to finish it by hand. A company with the draw off, or a training not published, makes it wait (the store leaves those out).
/// </summary>
public sealed class ScheduledDrawRunner(IDrawStore store, IScheduledDrawStore scheduled, DrawUrn urn, DrawSchedule schedule, IAuditTrail audit, TimeProvider clock)
{
    /// <summary>Draws every draw set ahead whose hour came; answers how many were drawn.</summary>
    public async Task<int> RunDueAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var drawn = 0;
        foreach (var training in (await scheduled.ScheduledAsync(cancellationToken)).GroupBy(draw => (draw.TenantId, draw.SipatEventId)))
        {
            var sipatEventId = training.Key.SipatEventId;
            var days = await schedule.DaysAsync(sipatEventId, cancellationToken);
            var due = training.Where(draw => DrawSchedule.At(draw, days) <= now).ToArray();
            foreach (var draw in due)
            {
                if (await RunAsync(draw, days[draw.DayId!.Value].Number, cancellationToken)) drawn++;
            }
        }

        return drawn;
    }

    private async Task<bool> RunAsync(PrizeDraw draw, int dayNumber, CancellationToken cancellationToken)
    {
        if (!await scheduled.TryStartScheduledAsync(draw.TenantId, draw.Id, cancellationToken)) return false;
        var company = new TenantId(draw.TenantId);
        var candidates = await urn.OfAsync(company, draw.SipatEventId, draw.UnitIds.Count == 0 ? PeopleScope.Everyone : PeopleScope.Of(draw.UnitIds),
            dayNumber, cancellationToken);
        var entries = candidates
            .Where(candidate => DrawRules.Eligible(candidate.DaysDone, candidate.DaysTotal, draw.Rule))
            .Select(candidate => new DrawEntry(candidate.Person.PersonId, candidate.Person.UnitId, candidate.DaysDone,
                DrawRules.Weight(candidate.DaysDone, draw.Chances)))
            .ToArray();
        var code = DrawRules.UrnCode(entries);
        await scheduled.FixUrnAsync(draw.TenantId, draw.Id, entries, code, cancellationToken);
        draw = draw with { Status = DrawStatus.Running, Entries = entries, UrnCode = code };

        while (DrawRules.Current(draw) is { } round)
        {
            var left = DrawRules.Urn(draw, round);
            DrawPick pick;
            if (left.Count == 0)
            {
                pick = new DrawPick(draw.Picks.Count, round.Index, null, DrawPickKind.Skipped, clock.GetUtcNow(), By: DrawRules.Automatic);
            }
            else
            {
                var tickets = left.Sum(entry => entry.Chances);
                var ticket = RandomNumberGenerator.GetInt32(tickets);
                pick = new DrawPick(draw.Picks.Count, round.Index, DrawRules.Choose(left, ticket).PersonId, DrawPickKind.Winner, clock.GetUtcNow(),
                    ticket, tickets, DrawRules.Automatic);
            }

            if (!await store.TryAddPickAsync(draw.TenantId, draw.Id, pick, cancellationToken)) return false;
            draw = draw with { Picks = [.. draw.Picks, pick] };
        }

        var now = clock.GetUtcNow();
        await store.SetStatusAsync(draw.TenantId, draw.Id, DrawStatus.Published, now, cancellationToken);
        await audit.WriteAsync(new AuditRecord(DrawRules.Automatic, company, "learning.draw.drawn_on_time", "prize_draw", draw.Id.ToString("D"), now),
            cancellationToken);
        return true;
    }
}
