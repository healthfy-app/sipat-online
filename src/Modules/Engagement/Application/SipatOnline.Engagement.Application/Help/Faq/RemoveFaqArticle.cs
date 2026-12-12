using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Faq;

public sealed class RemoveFaqArticle(HelpAccess access, IFaqStore store, HelpAudit audit) : IUseCase<RemoveFaqCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(RemoveFaqCommand command, CancellationToken cancellationToken)
    {
        var operation = access.Operation();
        if (!operation.IsSuccess) return Result<bool>.Failure(operation.Error);
        if (await store.FindAsync(command.Id, cancellationToken) is not { } article) return Result<bool>.Failure(HelpErrors.ArticleNotFound);
        store.Remove(article);
        await audit.ArticleAsync(operation.Value.User, "help.faq.removed", command.Id, cancellationToken);
        await store.SaveAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
