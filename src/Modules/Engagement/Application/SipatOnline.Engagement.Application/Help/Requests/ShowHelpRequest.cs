using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Application.Help.Counters;
using SipatOnline.Engagement.Application.Help.Lists;
using SipatOnline.Engagement.Application.Paces;

namespace SipatOnline.Engagement.Application.Help.Requests;

/// <summary>
/// A request with its conversation. Read by someone who is not of the side that asked, it is a visit, written down once in
/// a while: the page reads it again and again while it is open.
/// </summary>
public sealed class ShowHelpRequest(HelpCounters counters, IHelpQueries queries, IVisits visits, HelpOptions options, AuditedChange changes, AuditLines lines)
    : IUseCase<HelpRequestQuery, HelpThread>
{
    public async Task<Result<HelpThread>> HandleAsync(HelpRequestQuery query, CancellationToken cancellationToken)
    {
        var found = await counters.FindAsync(query.Counter, query.Id, cancellationToken);
        if (!found.IsSuccess) return found.Error;
        var (_, viewer, request) = found.Value;
        var reader = found.Value.Reader;
        if (!reader.Asking && visits.IsFirst($"help:{viewer.User:N}:{request.Id}", options.VisitKept))
            await changes.NoteAsync(lines.OnRequest(HelpAuditActions.Read(request), request), cancellationToken);
        return Result<HelpThread>.Success(await queries.ThreadAsync(request, reader, cancellationToken));
    }
}
