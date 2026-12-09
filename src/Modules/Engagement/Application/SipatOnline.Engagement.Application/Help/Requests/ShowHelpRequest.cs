using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Help.Counters;

namespace SipatOnline.Engagement.Application.Help.Requests;

/// <summary>A request with its conversation.</summary>
public sealed class ShowHelpRequest(HelpCounters counters, IHelpQueries queries) : IUseCase<HelpRequestQuery, HelpThread>
{
    public async Task<Result<HelpThread>> HandleAsync(HelpRequestQuery query, CancellationToken cancellationToken)
    {
        var found = await counters.FindAsync(query.Counter, query.Id, cancellationToken);
        return found.IsSuccess
            ? Result<HelpThread>.Success(await queries.ThreadAsync(found.Value.Request, found.Value.Reader, cancellationToken))
            : Result<HelpThread>.Failure(found.Error);
    }
}
