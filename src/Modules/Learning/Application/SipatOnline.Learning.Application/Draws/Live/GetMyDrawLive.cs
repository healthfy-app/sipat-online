using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Reports;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Live;

/// <summary>
/// The draw's screen for a participant: only a draw of a training they were given, of their own urn (the whole company's, or
/// their unit's: <see cref="DrawEntry.UnitOf"/>), that was not cancelled and, when set ahead, is already on a day; any other is
/// as if it did not exist. Who they are is read once and kept for a minute, so a company counting down together does not ask
/// the database at every look.
/// </summary>
public sealed class GetMyDrawLive(LearningActor actor, IParticipationReads participation, IDrawDirectory directory, IShortMemory memory, DrawLiveReading live)
    : IUseCase<MyDrawLiveQuery, DrawLive>
{
    /// <summary>How long who looks is kept, in milliseconds: their unit and their days are this old at most.</summary>
    public const int ViewerMilliseconds = 60_000;

    public async Task<Result<DrawLive>> HandleAsync(MyDrawLiveQuery query, CancellationToken cancellationToken)
    {
        var participant = actor.Participant();
        if (!participant.IsSuccess) return Result<DrawLive>.Failure(participant.Error);
        var (me, tenant) = participant.Value;
        if (await live.BoardAsync(tenant.Value, query.DrawId, cancellationToken) is not { } board ||
            !board.Draw.IsTold(board.ScheduledAt) ||
            await memory.KeptAsync($"draw-viewer:{tenant.Value:N}:{me:N}", _ => ViewerMilliseconds, token => ViewerAsync(tenant, me, token), cancellationToken) is not { } viewer ||
            !viewer.Takes(board.Draw.SipatEventId))
        {
            return Result<DrawLive>.Failure(DrawErrors.NotFound);
        }

        var draw = board.Draw;
        var entry = draw.EntryOf(me);
        var unit = DrawEntry.UnitOf(entry, viewer.UnitId);
        if (!draw.IsFor(unit)) return Result<DrawLive>.Failure(DrawErrors.NotFound);

        var shown = live.Show(board, DrawAddresses.Participants, unit);
        var place = viewer.PlaceIn(draw, board.DayNumber, entry);
        var won = shown.Winners.FirstOrDefault(winner => winner.PersonId == me);
        return Result<DrawLive>.Success(shown with
        {
            Mine = new DrawLiveMine(place.DaysDone, place.DaysTotal, place.InUrn, place.Chances, won?.Prize, won?.PrizeName, viewer.UnitIn(draw, entry, board.UnitNames)),
        });
    }

    private async Task<DrawViewer?> ViewerAsync(TenantId tenant, Guid me, CancellationToken cancellationToken) =>
        (await directory.PeopleAsync(tenant.Value, [me], cancellationToken)).GetValueOrDefault(me) is { } person
            ? DrawReading.ViewerOf(person, await participation.OfPersonAsync(tenant, me, cancellationToken))
            : null;
}
