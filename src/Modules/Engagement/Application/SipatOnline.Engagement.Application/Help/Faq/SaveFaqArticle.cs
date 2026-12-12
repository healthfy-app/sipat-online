using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Application.Help.Faq;

/// <summary>
/// The operation writes a frequent question, often out of what was asked: the request it came from is told which
/// question answers it.
/// </summary>
public sealed class SaveFaqArticle(HelpAccess access, IFaqStore store, IHelpRequestStore requests, HelpAudit audit, TimeProvider clock)
    : IUseCase<SaveFaqCommand, HelpArticleRow>
{
    public async Task<Result<HelpArticleRow>> HandleAsync(SaveFaqCommand command, CancellationToken cancellationToken)
    {
        var operation = access.Operation();
        if (!operation.IsSuccess) return Result<HelpArticleRow>.Failure(operation.Error);
        var draft = command.Draft;
        var question = HelpWords.Question(draft.Question);
        var answer = TextGuard.Clean(draft.Answer);
        if (question.Length is 0 or > HelpLimits.QuestionLength) return Result<HelpArticleRow>.Failure(HelpErrors.QuestionInvalid);
        if (answer.Length is 0 or > HelpLimits.AnswerLength) return Result<HelpArticleRow>.Failure(HelpErrors.AnswerInvalid);

        var now = clock.GetUtcNow();
        var found = await FindOrCreateAsync(command.Id, now, cancellationToken);
        if (!found.IsSuccess) return Result<HelpArticleRow>.Failure(found.Error);
        var article = found.Value;
        var by = operation.Value.User;
        article.Write(question, answer, HelpSubjects.OfAny(draft.Subject), FaqEntry.AudienceOf(draft.Audience), draft.Published, by, now);
        store.Put(article);
        if (draft.SourceRequestId is { } source && await requests.FindAsync(HelpScope.Everything, source, cancellationToken) is { } request)
        {
            request.Became(article.Id);
            requests.Put(request);
        }

        await audit.ArticleAsync(by, "help.faq.saved", article.Id, cancellationToken);
        await store.SaveAsync(cancellationToken);
        return Result<HelpArticleRow>.Success(FaqReading.Row(article));
    }

    private async Task<Result<FaqEntry>> FindOrCreateAsync(Guid? id, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (id is { } known)
            return await store.FindAsync(known, cancellationToken) is { } article ? Result<FaqEntry>.Success(article) : Result<FaqEntry>.Failure(HelpErrors.ArticleNotFound);
        if (await store.CountAsync(cancellationToken) >= HelpLimits.MaximumArticles) return Result<FaqEntry>.Failure(HelpErrors.TooManyArticles);
        return Result<FaqEntry>.Success(new FaqEntry(Guid.NewGuid(), await store.NextPositionAsync(cancellationToken), now));
    }
}
