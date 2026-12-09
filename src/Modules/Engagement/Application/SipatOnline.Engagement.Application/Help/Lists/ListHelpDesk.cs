using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Help.Counters;
using SipatOnline.Engagement.Application.Help.Faq;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Lists;

/// <summary>What the people of the company asked that is theirs to answer, counted by status, a page at a time.</summary>
public sealed class ListHelpDesk(HelpCounters counters, IHelpQueries queries) : IUseCase<HelpDeskQuery, HelpDesk>
{
    public async Task<Result<HelpDesk>> HandleAsync(HelpDeskQuery query, CancellationToken cancellationToken)
    {
        var seat = await counters.Of(HelpCounter.Desk).SeatAsync(cancellationToken);
        if (!seat.IsSuccess) return Result<HelpDesk>.Failure(seat.Error);
        var viewer = seat.Value;
        var scope = HelpScope.ToAnswer(viewer);
        var tally = await queries.TallyAsync(scope, null, cancellationToken);
        int Count(HelpStatus status) => tally.Where(item => item.Status == status).Sum(item => item.Count);
        var status = HelpViews.StatusOf(query.View);
        var rows = await queries.RowsAsync(new HelpList(scope, Statuses: HelpViews.Only(status), Subject: query.Subject, Search: query.Search, OrderedFor: status),
            query.Offset, cancellationToken);
        return Result<HelpDesk>.Success(new HelpDesk(viewer.Operation, new HelpCounts(Count(HelpStatus.Waiting), Count(HelpStatus.Answered),
            Count(HelpStatus.Closed)), rows.Items, rows.More));
    }
}
