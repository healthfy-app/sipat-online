using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// The participant's draws, while the company has the draw turned on (off, none): each draw of their trainings, set ahead
/// or made by hand, and a training with no draw yet once. Only the draws of their own urn: of the whole company, or of their
/// unit; the others' units are never shown.
/// </summary>
public sealed class ListMyDraws(LearningActor actor, ILearningStore learningStore, IDrawDirectory directory, IDrawStore store, DrawReading reading,
    DrawSchedule schedule)
    : IUseCase<MyDrawsQuery, IReadOnlyList<MyDraw>>
{
    public async Task<Result<IReadOnlyList<MyDraw>>> HandleAsync(MyDrawsQuery query, CancellationToken cancellationToken)
    {
        var participant = actor.Participant();
        if (!participant.IsSuccess) return Result<IReadOnlyList<MyDraw>>.Failure(participant.Error);
        var tenantId = participant.Value.Tenant.Value;
        if (!await directory.IsOnAsync(tenantId, cancellationToken)) return Result<IReadOnlyList<MyDraw>>.Success([]);

        var me = participant.Value.Id;
        if ((await directory.PeopleAsync(tenantId, [me], cancellationToken)).GetValueOrDefault(me) is not { } person)
        {
            return Result<IReadOnlyList<MyDraw>>.Success([]);
        }

        var rows = (await learningStore.ListParticipantProgressAsync(participant.Value.Tenant, me, cancellationToken))
            .Where(row => row.SipatEventId is not null)
            .ToLookup(row => row.SipatEventId!.Value);
        var draws = (await store.ListAsync(tenantId, null, cancellationToken))
            .Where(draw => draw.Status != DrawStatus.Cancelled && (draw.UnitIds.Count == 0 || (person.UnitId is { } unit && draw.UnitIds.Contains(unit))))
            .ToLookup(draw => draw.SipatEventId);
        var cards = new List<MyDraw>();
        foreach (var training in (await directory.TrainingsAsync(tenantId, cancellationToken)).Where(training => rows[training.Id].Any()))
        {
            var mine = rows[training.Id].ToArray();
            (int Done, int Total) count(int? upToDay)
            {
                var days = mine.Where(row => upToDay is null || row.DayPosition is null || row.DayPosition <= upToDay).ToArray();
                return (days.Count(row => row.IsCompleted), days.Length);
            }

            var dayOf = draws[training.Id].Any(draw => draw.IsScheduled) ? await schedule.DaysAsync(training.Id, cancellationToken) : null;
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
                var entry = draw.Entries.FirstOrDefault(item => item.PersonId == me);
                var winners = draw.Status == DrawStatus.Published ? await reading.WinnersAsync(tenantId, draw, person.UnitId, cancellationToken) : [];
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
                    draw.Status == DrawStatus.Scheduled ? null : draw.UrnCode, draw.Entries.Count, DrawRules.Prizes(draw, DrawRules.LearnerPhotos),
                    draw.Id, draw.Name, day?.Number, dayOf is null ? null : DrawSchedule.At(draw, dayOf)));
            }
        }

        return Result<IReadOnlyList<MyDraw>>.Success(cards
            .OrderByDescending(card => card.EndsAt)
            .ThenBy(card => card.ScheduledAt ?? DateTimeOffset.MaxValue)
            .ToArray());
    }
}
