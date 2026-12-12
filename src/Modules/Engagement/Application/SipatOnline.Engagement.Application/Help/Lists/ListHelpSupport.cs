using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Help.Counters;
using SipatOnline.Engagement.Application.Help.Faq;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Lists;

/// <summary>What the administration asked the operation, with the frequent questions written for the administration.</summary>
public sealed class ListHelpSupport(HelpCounters counters, IHelpQueries queries, FaqReading faq) : IUseCase<HelpSupportQuery, HelpSupport>
{
    public async Task<Result<HelpSupport>> HandleAsync(HelpSupportQuery query, CancellationToken cancellationToken)
    {
        var seat = await counters.Of(HelpCounter.Support).SeatAsync(cancellationToken);
        if (!seat.IsSuccess) return Result<HelpSupport>.Failure(seat.Error);
        var viewer = seat.Value;
        var rows = await queries.RowsAsync(new HelpList(HelpScope.Support(viewer), Statuses: HelpViews.OfSupport(query.View)), query.Offset, cancellationToken);
        return Result<HelpSupport>.Success(new HelpSupport(viewer.Operation, await faq.ForAsync(HelpAudience.Administration, cancellationToken), rows.Items, rows.More));
    }
}
