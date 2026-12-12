using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Help.Counters;

namespace SipatOnline.Engagement.Application.Help.Requests;

/// <summary>Ends a request, for whichever side says so. Writing in it again opens it again.</summary>
public sealed class CloseHelpRequest(HelpCounters counters, HelpRecords records, IHelpQueries queries, TimeProvider clock) : IUseCase<CloseHelpCommand, HelpThread>
{
    public async Task<Result<HelpThread>> HandleAsync(CloseHelpCommand command, CancellationToken cancellationToken)
    {
        var found = await counters.FindAsync(command.Counter, command.Id, cancellationToken);
        if (!found.IsSuccess) return Result<HelpThread>.Failure(found.Error);
        var (counter, viewer, request) = found.Value;
        var side = counter.SideFor(viewer, request);
        if (!side.IsSuccess) return Result<HelpThread>.Failure(side.Error);
        await records.ClosedAsync(request, viewer.User, clock.GetUtcNow(), cancellationToken);
        return Result<HelpThread>.Success(await queries.ThreadAsync(request, found.Value.Reader, cancellationToken));
    }
}
