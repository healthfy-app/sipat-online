using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Draws.Board;
using SipatOnline.Learning.Application.Reports;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Mine;

/// <summary>
/// The participant's draws, while the company has the draw turned on (off, none): each draw of their trainings, set ahead
/// or made by hand, and a training with no draw yet once. Only the draws of their own urn: of the whole company, or of their
/// unit (<see cref="DrawEntry.UnitOf"/>); the others' units are never shown. What the whole company shares is read once for all
/// (<see cref="CompanyDrawsReading"/>); of the urns, only the person's own entries are read.
/// </summary>
public sealed class ListMyDraws(LearningActor actor, IParticipationReads participation, IDrawDirectory directory, IDrawOutlines store, CompanyDrawsReading company)
    : IUseCase<MyDrawsQuery, IReadOnlyList<MyDraw>>
{
    public async Task<Result<IReadOnlyList<MyDraw>>> HandleAsync(MyDrawsQuery query, CancellationToken cancellationToken)
    {
        var participant = actor.Participant();
        if (!participant.IsSuccess) return Result<IReadOnlyList<MyDraw>>.Failure(participant.Error);
        var (me, tenant) = participant.Value;
        if (await company.ReadAsync(tenant.Value, cancellationToken) is not { } shared) return Result<IReadOnlyList<MyDraw>>.Success([]);

        if ((await directory.PeopleAsync(tenant.Value, [me], cancellationToken)).GetValueOrDefault(me) is not { } person)
        {
            return Result<IReadOnlyList<MyDraw>>.Success([]);
        }

        var viewer = DrawReading.ViewerOf(person, await participation.OfPersonAsync(tenant, me, cancellationToken));
        var entries = shared.Draws.Count == 0 ? new Dictionary<Guid, DrawEntry>() : await store.EntriesOfAsync(tenant.Value, me, cancellationToken);
        var draws = shared.Draws.Where(outline => outline.Draw.IsFor(DrawEntry.UnitOf(entries.GetValueOrDefault(outline.Draw.Id), viewer.UnitId)))
            .ToLookup(outline => outline.Draw.SipatEventId);
        var cards = new MyDrawCards(shared, viewer, draws, entries);
        return Result<IReadOnlyList<MyDraw>>.Success(shared.Trainings
            .Where(training => viewer.Takes(training.Id))
            .SelectMany(cards.Of)
            .OrderByDescending(card => card.EndsAt)
            .ThenBy(card => card.ScheduledAt ?? DateTimeOffset.MaxValue)
            .ToArray());
    }
}
