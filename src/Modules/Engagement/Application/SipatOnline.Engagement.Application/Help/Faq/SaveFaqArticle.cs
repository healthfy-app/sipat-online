using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Application.Help.Faq;

/// <summary>
/// The operation writes a frequent question, often out of what was asked: the request it came from is told which
/// question answers it.
/// </summary>
public sealed class SaveFaqArticle(HelpAccess access, IFaqStore store, IHelpRequestStore requests, AuditedChange changes, AuditLines lines, TimeProvider clock)
    : IUseCase<SaveFaqCommand, HelpArticleRow>
{
    public async Task<Result<HelpArticleRow>> HandleAsync(SaveFaqCommand command, CancellationToken cancellationToken)
    {
        var operation = access.Operation();
        if (!operation.IsSuccess) return operation.Error;
        var draft = command.Draft;
        var question = HelpWords.Question(draft.Question);
        var answer = TextGuard.Clean(draft.Answer);
        if (question.Length is 0 or > HelpLimits.QuestionLength) return HelpErrors.QuestionInvalid;
        if (answer.Length is 0 or > HelpLimits.AnswerLength) return HelpErrors.AnswerInvalid;
        var now = clock.GetUtcNow();
        var found = await FindOrCreateAsync(command.Id, now, cancellationToken);
        if (!found.IsSuccess) return found.Error;
        var article = found.Value;
        var content = new FaqContent(question, answer, HelpSubjects.OfAny(draft.Subject), FaqEntry.AudienceOf(draft.Audience), draft.Published);
        article.Write(content, operation.Value.User, now);
        var kept = await changes.RunAsync(token => KeepAsync(article, draft.SourceRequestId, token), _ => lines.OnArticle(HelpAuditActions.FaqSaved, article.Id), cancellationToken);
        return kept.Map(FaqReading.Row);
    }

    private async Task<Result<FaqEntry>> KeepAsync(FaqEntry article, long? sourceId, CancellationToken cancellationToken)
    {
        await store.KeepAsync(article, cancellationToken);
        if (sourceId is { } source && await requests.HoldAsync(HelpScope.Everything, source, cancellationToken) is { } request)
        {
            request.Became(article.Id);
            await requests.UpdateAsync(request, cancellationToken);
        }

        return Result<FaqEntry>.Success(article);
    }

    private async Task<Result<FaqEntry>> FindOrCreateAsync(Guid? id, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (id is { } known) return await store.FindAsync(known, cancellationToken) is { } article ? Result<FaqEntry>.Success(article) : HelpErrors.ArticleNotFound;
        if (await store.CountAsync(cancellationToken) >= HelpLimits.MaximumArticles) return HelpErrors.TooManyArticles;
        return Result<FaqEntry>.Success(new FaqEntry(Guid.NewGuid(), await store.NextPositionAsync(cancellationToken), now));
    }
}
