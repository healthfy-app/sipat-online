using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Help.Counters;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Lists;

/// <summary>
/// The operation's desk: the support every company asked, counted by status, and what their people asked them, which it
/// reads to know what is asked the most. Of one company only, when it is given.
/// </summary>
public sealed class ListOperationHelp(HelpAccess access, IHelpQueries queries, HelpOptions options, TimeProvider clock) : IUseCase<OperationHelpQuery, HelpOperationDesk>
{
    public async Task<Result<HelpOperationDesk>> HandleAsync(OperationHelpQuery query, CancellationToken cancellationToken)
    {
        var operation = access.Operation();
        if (!operation.IsSuccess) return Result<HelpOperationDesk>.Failure(operation.Error);
        var companies = await queries.CompaniesAsync(cancellationToken);
        var tally = await queries.TallyAsync(HelpScope.Everything, query.CompanyId, cancellationToken);
        int Count(bool toOperation, HelpStatus status) => tally.Where(item => item.ToOperation == toOperation && item.Status == status).Sum(item => item.Count);

        var (ofPeople, lately) = (query.View == HelpViews.Participants, query.View == HelpViews.Lately);
        var chosen = HelpViews.StatusOf(ofPeople ? query.Status : query.View);
        var list = new HelpList(HelpScope.Everything, query.CompanyId, ToOperation: lately ? null : !ofPeople, HelpViews.Only(chosen), query.Subject, query.Search, chosen,
            Companies: true, Since: lately ? options.DemandSince(clock.GetUtcNow()) : null);
        var rows = await queries.RowsAsync(list, query.Offset, cancellationToken);
        return Result<HelpOperationDesk>.Success(new HelpOperationDesk(
            new HelpOperationCounts(Count(true, HelpStatus.Waiting), Count(true, HelpStatus.Answered), Count(true, HelpStatus.Closed), Count(false, HelpStatus.Waiting)),
            companies, rows.Items, rows.More));
    }
}
