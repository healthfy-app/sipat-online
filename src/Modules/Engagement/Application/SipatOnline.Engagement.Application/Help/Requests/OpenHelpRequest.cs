using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Help.Counters;
using SipatOnline.Engagement.Application.Help.Lists;

namespace SipatOnline.Engagement.Application.Help.Requests;

/// <summary>A person asks the administration of their company for help.</summary>
public sealed class OpenHelpRequest(HelpCounters counters, HelpOpening opening, IHelpQueries queries) : IUseCase<OpenHelpCommand, HelpThread>
{
    public async Task<Result<HelpThread>> HandleAsync(OpenHelpCommand command, CancellationToken cancellationToken)
    {
        var counter = counters.Of(HelpCounter.Person);
        var seat = await counter.SeatAsync(cancellationToken);
        if (!seat.IsSuccess) return Result<HelpThread>.Failure(seat.Error);
        var opened = await opening.OpenAsync(seat.Value, command.Ask, toOperation: false, originId: null, cancellationToken);
        return opened.IsSuccess
            ? Result<HelpThread>.Success(await queries.ThreadAsync(opened.Value, counter.ReaderFor(seat.Value, opened.Value), cancellationToken))
            : Result<HelpThread>.Failure(opened.Error);
    }
}
