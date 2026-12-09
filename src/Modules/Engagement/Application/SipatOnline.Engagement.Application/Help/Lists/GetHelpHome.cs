using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Help.Counters;
using SipatOnline.Engagement.Application.Help.Faq;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Lists;

/// <summary>The help of a person: the frequent questions for the participants, and what they asked.</summary>
public sealed class GetHelpHome(HelpCounters counters, IHelpQueries queries, FaqReading faq) : IUseCase<HelpHomeQuery, HelpHome>
{
    public async Task<Result<HelpHome>> HandleAsync(HelpHomeQuery query, CancellationToken cancellationToken)
    {
        var seat = await counters.Of(HelpCounter.Person).SeatAsync(cancellationToken);
        if (!seat.IsSuccess) return Result<HelpHome>.Failure(seat.Error);
        var rows = await queries.RowsAsync(new HelpList(HelpScope.Mine(seat.Value)), 0, cancellationToken);
        return Result<HelpHome>.Success(new HelpHome(await faq.ForAsync(HelpAudience.Participants, cancellationToken), rows.Items));
    }
}
