using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Reports;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// The participant's draws, while the company has the draw turned on (off, none): each draw of their trainings, set ahead
/// or made by hand, and a training with no draw yet once. Only the draws of their own urn: of the whole company, or of their
/// unit; the others' units are never shown. What the whole company shares is read once for all (<see cref="CompanyDrawsReading"/>);
/// of the urns, only the person's own entries are read.
/// </summary>
public sealed class ListMyDraws(LearningActor actor, IParticipationReads participation, IDrawDirectory directory, IDrawOutlines store, CompanyDrawsReading company)
    : IUseCase<MyDrawsQuery, IReadOnlyList<MyDraw>>
{
    public async Task<Result<IReadOnlyList<MyDraw>>> HandleAsync(MyDrawsQuery query, CancellationToken cancellationToken)
    {
        var participant = actor.Participant();
        if (!participant.IsSuccess) return Result<IReadOnlyList<MyDraw>>.Failure(participant.Error);
        var tenantId = participant.Value.Tenant.Value;
        if (await company.ReadAsync(tenantId, cancellationToken) is not { } shared) return Result<IReadOnlyList<MyDraw>>.Success([]);

        var me = participant.Value.Id;
        if ((await directory.PeopleAsync(tenantId, [me], cancellationToken)).GetValueOrDefault(me) is not { } person)
        {
            return Result<IReadOnlyList<MyDraw>>.Success([]);
        }

        var rows = (await participation.OfPersonAsync(participant.Value.Tenant, me, cancellationToken))
            .Where(row => row.SipatEventId is not null)
            .ToLookup(row => row.SipatEventId!.Value);
        var outlines = shared.Draws
            .Where(item => item.Draw.UnitIds.Count == 0 || (person.UnitId is { } unit && item.Draw.UnitIds.Contains(unit)))
            .ToArray();
        var urnPeople = outlines.ToDictionary(item => item.Draw.Id, item => item.UrnPeople);
        var draws = outlines.Select(item => item.Draw).ToLookup(draw => draw.SipatEventId);
        var myEntries = outlines.Length == 0 ? new Dictionary<Guid, DrawEntry>() : await store.EntriesOfAsync(tenantId, me, cancellationToken);
        var cards = new List<MyDraw>();
        foreach (var training in shared.Trainings.Where(training => rows[training.Id].Any()))
        {
            var mine = rows[training.Id].ToArray();
            (int Done, int Total) count(int? upToDay)
            {
                var days = mine.Where(row => upToDay is null || row.DayPosition is null || row.DayPosition <= upToDay).ToArray();
                return (days.Count(row => row.IsCompleted), days.Length);
            }

            var dayOf = draws[training.Id].Any(draw => draw.IsScheduled) ? shared.Days.GetValueOrDefault(training.Id) : null;
            // a draw set ahead that is on no day yet (or whose day left the training) has no moment: it is not announced
            var ofTraining = draws[training.Id]
                .Where(draw => draw.Status != DrawStatus.Scheduled || (dayOf is not null && DrawSchedule.At(draw, dayOf) is not null))
                .ToArray();
            if (ofTraining.Length == 0)
            {
                var (done, total) = count(null);
                cards.Add(new MyDraw(training.Id, training.Title, training.EndsAt, done, total, MyDrawStage.Waiting, false, 0, null, false, null, null, null,
                    [], null, 0, []));
                continue;
            }

            foreach (var draw in ofTraining)
            {
                var day = dayOf is not null && draw.DayId is { } dayId ? dayOf.GetValueOrDefault(dayId) : null;
                var (done, total) = count(day?.Number);
                var entry = myEntries.GetValueOrDefault(draw.Id);
                var winners = shared.Winners.TryGetValue(draw.Id, out var byRound) ? DrawReading.WinnersOf(byRound, person.UnitId) : [];
                var won = winners.FirstOrDefault(winner => winner.PersonId == me);
                var stage = draw.Status switch
                {
                    DrawStatus.Published => MyDrawStage.Published,
                    DrawStatus.Running => MyDrawStage.Running,
                    _ => MyDrawStage.Waiting,
                };
                // while it waits there is no urn yet: the person is told how it would be if it were drawn now
                var waits = draw.Status == DrawStatus.Scheduled;
                var inUrn = waits ? DrawRules.Eligible(done, total, draw.Rule) : entry is not null;
                var chances = !inUrn ? 0 : waits ? DrawRules.Weight(done, draw.Chances) : entry!.Chances;
                cards.Add(new MyDraw(training.Id, training.Title, training.EndsAt, done, total, stage, inUrn, chances,
                    draw.Mode == DrawMode.Unit ? person.UnitName : null, won is not null, won?.Prize, won?.PrizeName, draw.PublishedAt, winners,
                    draw.Status == DrawStatus.Scheduled ? null : draw.UrnCode, urnPeople[draw.Id], DrawRules.Prizes(draw, DrawAddresses.Participants),
                    draw.Id, draw.Name, day?.Number, dayOf is null ? null : DrawSchedule.At(draw, dayOf)));
            }
        }

        return Result<IReadOnlyList<MyDraw>>.Success(cards
            .OrderByDescending(card => card.EndsAt)
            .ThenBy(card => card.ScheduledAt ?? DateTimeOffset.MaxValue)
            .ToArray());
    }
}
