using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Faq;

/// <summary>Takes an article off the frequent questions.</summary>
public sealed class RemoveFaqArticle(HelpAccess access, IFaqStore store, AuditedChange changes, AuditLines lines) : IUseCase<RemoveFaqCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RemoveFaqCommand command, CancellationToken cancellationToken)
    {
        var operation = access.Operation();
        if (!operation.IsSuccess) return operation.Error;
        return await changes.KeepAsync(
            async token => await store.RemoveAsync(command.Id, token)
                ? ChangeTrace.Of(lines.OnArticle(HelpAuditActions.FaqRemoved, command.Id))
                : HelpErrors.ArticleNotFound,
            cancellationToken);
    }
}
