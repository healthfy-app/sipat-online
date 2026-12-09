using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Counters;

/// <summary>Every side of the help, and the request one of them reaches.</summary>
public sealed class HelpCounters(IEnumerable<IHelpCounter> counters, IHelpRequestStore requests)
{
    public IHelpCounter Of(HelpCounter kind) => counters.Single(counter => counter.Kind == kind);

    /// <summary>Who is at that side, and the request, when it is one they reach.</summary>
    public async Task<Result<HelpAtCounter>> FindAsync(HelpCounter kind, long id, CancellationToken cancellationToken)
    {
        var counter = Of(kind);
        var seat = await counter.SeatAsync(cancellationToken);
        if (!seat.IsSuccess) return Result<HelpAtCounter>.Failure(seat.Error);
        return await requests.FindAsync(counter.ScopeOf(seat.Value), id, cancellationToken) is { } request
            ? Result<HelpAtCounter>.Success(new HelpAtCounter(counter, seat.Value, request))
            : Result<HelpAtCounter>.Failure(HelpErrors.NotFound);
    }
}
