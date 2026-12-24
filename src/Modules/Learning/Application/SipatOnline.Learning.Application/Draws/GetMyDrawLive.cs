using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Reports;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// The draw's screen for a participant: only a draw of a training they were given, of their own urn (the whole company's, or
/// their unit's), that was not cancelled and, when set ahead, is already on a day; any other is as if it did not exist. Who
/// they are is read once and kept for a minute, so a company counting down together does not ask the database at every look.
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
        var (tenant, me) = (participant.Value.Tenant, participant.Value.Id);
        if (await live.BoardAsync(tenant.Value, query.DrawId, cancellationToken) is not { } board ||
            board.Draw.Status == DrawStatus.Cancelled ||
            (board.Draw.Status == DrawStatus.Scheduled && board.ScheduledAt is null) ||
            await memory.KeptAsync($"draw-viewer:{tenant.Value:N}:{me:N}", _ => ViewerMilliseconds, token => ViewerAsync(tenant, me, token), cancellationToken) is not { } viewer ||
            !viewer.Days.Any(day => day.SipatEventId == board.Draw.SipatEventId) ||
            (board.Draw.UnitIds.Count > 0 && (viewer.UnitId is not { } unit || !board.Draw.UnitIds.Contains(unit))))
        {
            return Result<DrawLive>.Failure(DrawErrors.NotFound);
        }

        var draw = board.Draw;
        var shown = live.Show(board, DrawAddresses.Participants, viewer.UnitId);
        // a draw on a day counts the days up to it, as the urn will
        var days = viewer.Days.Where(day => day.SipatEventId == draw.SipatEventId && (board.DayNumber is null || day.DayPosition is null || day.DayPosition <= board.DayNumber)).ToArray();
        var (done, total) = (days.Count(day => day.Done), days.Length);
        var entry = draw.Entries.FirstOrDefault(item => item.PersonId == me);
        // while it waits there is no urn yet: they are told how it would be if it were drawn now
        var waits = draw.Status == DrawStatus.Scheduled;
        var inUrn = waits ? DrawRules.Eligible(done, total, draw.Rule) : entry is not null;
        var chances = !inUrn ? 0 : waits ? DrawRules.Weight(done, draw.Chances) : entry!.Chances;
        var won = shown.Winners.FirstOrDefault(winner => winner.PersonId == me);
        return Result<DrawLive>.Success(shown with
        {
            Mine = new DrawLiveMine(done, total, inUrn, chances, won?.Prize, won?.PrizeName, draw.Mode == DrawMode.Unit ? viewer.UnitName : null),
        });
    }

    private async Task<DrawViewer?> ViewerAsync(TenantId tenant, Guid me, CancellationToken cancellationToken)
    {
        if ((await directory.PeopleAsync(tenant.Value, [me], cancellationToken)).GetValueOrDefault(me) is not { } person) return null;
        var days = (await participation.OfPersonAsync(tenant, me, cancellationToken))
            .Where(row => row.SipatEventId is not null)
            .Select(row => (row.SipatEventId!.Value, row.DayPosition, row.IsCompleted))
            .ToArray();
        return new DrawViewer(person.UnitId, person.UnitName, days);
    }
}
