using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Counters;

/// <summary>Every side of the help, and the request one of them reaches.</summary>
public sealed class HelpCounters(IEnumerable<IHelpCounter> counters, IHelpRequestStore requests)
{
    public IHelpCounter Of(HelpCounter kind) => counters.Single(counter => counter.Kind == kind);

    /// <summary>Who is at that side, and the request, when it is one they reach.</summary>
    public Task<Result<HelpAtCounter>> FindAsync(HelpCounter kind, long id, CancellationToken cancellationToken) =>
        AtAsync(kind, scope => requests.FindAsync(scope, id, cancellationToken), cancellationToken);

    /// <summary>The same, to change the request: until the transaction ends nobody else does.</summary>
    public Task<Result<HelpAtCounter>> HoldAsync(HelpCounter kind, long id, CancellationToken cancellationToken) =>
        AtAsync(kind, scope => requests.HoldAsync(scope, id, cancellationToken), cancellationToken);

    private async Task<Result<HelpAtCounter>> AtAsync(HelpCounter kind, Func<HelpScope, Task<HelpRequest?>> find, CancellationToken cancellationToken)
    {
        var counter = Of(kind);
        var seat = await counter.SeatAsync(cancellationToken);
        if (!seat.IsSuccess) return seat.Error;
        return await find(counter.ScopeOf(seat.Value)) is { } request
            ? Result<HelpAtCounter>.Success(new HelpAtCounter(counter, seat.Value, request))
            : HelpErrors.NotFound;
    }
}
