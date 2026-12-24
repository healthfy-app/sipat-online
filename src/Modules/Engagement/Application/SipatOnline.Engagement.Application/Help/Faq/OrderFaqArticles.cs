using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;

namespace SipatOnline.Engagement.Application.Help.Faq;

/// <summary>Puts the frequent questions in the order given; the ones not given follow as they were.</summary>
public sealed class OrderFaqArticles(HelpAccess access, IFaqStore store, AuditedChange changes, AuditLines lines) : IUseCase<OrderFaqCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(OrderFaqCommand command, CancellationToken cancellationToken)
    {
        var operation = access.Operation();
        if (!operation.IsSuccess) return operation.Error;
        var all = (await store.AllAsync(cancellationToken)).Select(item => item.Id).ToArray();
        var wanted = (command.Ids ?? []).Distinct().Where(all.Contains).ToArray();
        return await changes.KeepAsync(
            async token => ChangeTrace.When(await store.OrderAsync([.. wanted, .. all.Except(wanted)], token), lines.OnFaq(HelpAuditActions.FaqOrdered)),
            cancellationToken);
    }
}
