using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Help.Requests;

namespace SipatOnline.Engagement.Application.Help.Faq;

/// <summary>Every frequent question, and what was asked the most lately, with how many questions already answer each subject.</summary>
public sealed class GetFaqDesk(HelpAccess access, IFaqStore store, IHelpQueries queries, HelpOptions options, TimeProvider clock) : IUseCase<FaqDeskQuery, HelpFaqDesk>
{
    public async Task<Result<HelpFaqDesk>> HandleAsync(FaqDeskQuery query, CancellationToken cancellationToken)
    {
        var operation = access.Operation();
        if (!operation.IsSuccess) return Result<HelpFaqDesk>.Failure(operation.Error);
        var items = await store.AllAsync(cancellationToken);
        var asked = await queries.AskedSinceAsync(clock.GetUtcNow() - TimeSpan.FromDays(options.DemandDays), cancellationToken);
        var demand = asked.GroupBy(item => item.Subject).Select(group => new HelpDemand(group.Key, group.Sum(item => item.Count),
                group.Where(item => !item.ToOperation).Sum(item => item.Count), group.Where(item => item.ToOperation).Sum(item => item.Count),
                items.Count(item => item.Published && item.Subject == group.Key)))
            .OrderByDescending(item => item.Requests).ThenBy(item => item.Subject, StringComparer.Ordinal).ToArray();
        return Result<HelpFaqDesk>.Success(new HelpFaqDesk(items.Select(FaqReading.Row).ToArray(), demand, options.DemandDays));
    }
}
