using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Faq;

/// <summary>Puts the frequent questions in the order given; the ones not given follow as they were.</summary>
public sealed class OrderFaqArticles(HelpAccess access, IFaqStore store) : IUseCase<OrderFaqCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(OrderFaqCommand command, CancellationToken cancellationToken)
    {
        var operation = access.Operation();
        if (!operation.IsSuccess) return Result<bool>.Failure(operation.Error);
        var all = await store.AllAsync(cancellationToken);
        var wanted = (command.Ids ?? []).Distinct().Select(id => all.FirstOrDefault(item => item.Id == id)).OfType<FaqEntry>().ToArray();
        var position = 0;
        foreach (var article in wanted.Concat(all.Except(wanted)))
        {
            article.MoveTo(position++);
            store.Put(article);
        }

        await store.SaveAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
