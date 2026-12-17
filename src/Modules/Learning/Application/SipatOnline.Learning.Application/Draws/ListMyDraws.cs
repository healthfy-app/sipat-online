using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// The participant's draws: one per training of theirs, while the company has the draw turned on (off, none). Only the
/// draw of their own urn: of the whole company, or of their unit; the others' units are never shown.
/// </summary>
public sealed class ListMyDraws(LearningActor actor, ILearningStore learningStore, IDrawDirectory directory, IDrawStore store, DrawReading reading)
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

        var days = (await learningStore.ListParticipantProgressAsync(participant.Value.Tenant, me, cancellationToken))
            .Where(row => row.SipatEventId is not null)
            .GroupBy(row => row.SipatEventId!.Value)
            .ToDictionary(group => group.Key, group => (Done: group.Count(row => row.IsCompleted), Total: group.Count()));
        var draws = (await store.ListAsync(tenantId, null, cancellationToken))
            .Where(draw => draw.Status != DrawStatus.Cancelled && (draw.UnitIds.Count == 0 || (person.UnitId is { } unit && draw.UnitIds.Contains(unit))))
            .ToLookup(draw => draw.SipatEventId);
        var cards = new List<MyDraw>();
        foreach (var training in (await directory.TrainingsAsync(tenantId, cancellationToken)).Where(training => days.ContainsKey(training.Id)))
        {
            var (done, total) = days[training.Id];
            var draw = draws[training.Id].FirstOrDefault();
            var entry = draw?.Entries.FirstOrDefault(item => item.PersonId == me);
            var winners = draw?.Status == DrawStatus.Published ? await reading.WinnersAsync(tenantId, draw, person.UnitId, cancellationToken) : [];
            var mine = winners.FirstOrDefault(winner => winner.PersonId == me);
            cards.Add(new MyDraw(training.Id, training.Title, training.EndsAt, done, total,
                draw is null ? MyDrawStage.Waiting : draw.Status == DrawStatus.Published ? MyDrawStage.Published : MyDrawStage.Running,
                entry is not null, entry?.Chances ?? 0, draw?.Mode == DrawMode.Unit ? person.UnitName : null, mine is not null, mine?.Prize, mine?.PrizeName, draw?.PublishedAt, winners, draw?.UrnCode, draw?.Entries.Count ?? 0,
                draw is null ? [] : DrawRules.Prizes(draw, DrawRules.LearnerPhotos)));
        }

        return Result<IReadOnlyList<MyDraw>>.Success(cards.OrderByDescending(card => card.EndsAt).ToArray());
    }
}
