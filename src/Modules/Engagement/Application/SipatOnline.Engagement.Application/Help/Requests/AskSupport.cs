using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Help.Counters;
using SipatOnline.Engagement.Application.Help.Lists;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Requests;

/// <summary>The administration of a company asks the operation, on its own or about what a person of the company asked.</summary>
public sealed class AskSupport(HelpCounters counters, IHelpRequestStore requests, HelpOpening opening, IHelpQueries queries) : IUseCase<AskSupportCommand, HelpThread>
{
    public async Task<Result<HelpThread>> HandleAsync(AskSupportCommand command, CancellationToken cancellationToken)
    {
        var counter = counters.Of(HelpCounter.Support);
        var seat = await counter.SeatAsync(cancellationToken);
        if (!seat.IsSuccess) return Result<HelpThread>.Failure(seat.Error);
        var viewer = seat.Value;
        if (viewer.Operation) return Result<HelpThread>.Failure(HelpErrors.SupportAskedByAdministration);
        if (command.Ask.OriginId is { } originId && !await requests.ExistsAsync(HelpScope.ToAnswer(viewer), originId, cancellationToken))
            return Result<HelpThread>.Failure(HelpErrors.NotFound);
        var opened = await opening.OpenAsync(viewer, command.Ask, toOperation: true, command.Ask.OriginId, cancellationToken);
        return opened.IsSuccess
            ? Result<HelpThread>.Success(await queries.ThreadAsync(opened.Value, counter.ReaderFor(viewer, opened.Value), cancellationToken))
            : Result<HelpThread>.Failure(opened.Error);
    }
}
