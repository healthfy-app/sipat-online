using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Application.Help.Counters;
using SipatOnline.Engagement.Application.Help.Lists;

namespace SipatOnline.Engagement.Application.Help.Requests;

/// <summary>Ends a request, for whichever side says so. Writing in it again opens it again.</summary>
public sealed class CloseHelpRequest(HelpChanges changes, IHelpRequestStore requests, IHelpQueries queries, AuditLines lines, TimeProvider clock)
    : IUseCase<CloseHelpCommand, HelpThread>
{
    public async Task<Result<HelpThread>> HandleAsync(CloseHelpCommand command, CancellationToken cancellationToken)
    {
        var closed = await changes.ChangeAsync(command.Counter, command.Id, CloseAsync, cancellationToken);
        return closed.IsSuccess
            ? Result<HelpThread>.Success(await queries.ThreadAsync(closed.Value.Request, closed.Value.Reader, cancellationToken))
            : closed.Error;
    }

    private async Task<Result<ChangeTrace>> CloseAsync(HelpAtCounter at, CancellationToken cancellationToken)
    {
        var (counter, viewer, request) = at;
        var side = counter.SideFor(viewer, request);
        if (!side.IsSuccess) return side.Error;
        if (!request.Close(viewer.User, clock.GetUtcNow())) return ChangeTrace.None;
        await requests.UpdateAsync(request, cancellationToken);
        return ChangeTrace.Of(lines.OnRequest(HelpAuditActions.Closed(request), request));
    }
}
