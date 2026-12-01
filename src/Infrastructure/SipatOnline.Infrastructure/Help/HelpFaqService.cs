using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;

namespace SipatOnline.Infrastructure.Help;

/// <summary>A frequent question, as who it is for reads it.</summary>
public sealed record HelpArticle(Guid Id, string Question, string Answer, string Subject);

/// <summary>A frequent question, as the operation writes it. <paramref name="Audience"/>: everyone, participants or administration.</summary>
public sealed record HelpArticleRow(Guid Id, string Question, string Answer, string Subject, string Audience, bool Published, DateTimeOffset UpdatedAt);

/// <param name="SourceRequestId">The request it came from, when it did.</param>
public sealed record HelpArticleDraft(string? Question, string? Answer, string? Subject, string? Audience, bool Published, long? SourceRequestId = null);

/// <summary>
/// How much a subject is asked about, and how many questions there are published about it: the ones asked a lot and
/// without any are the ones to write.
/// </summary>
public sealed record HelpDemand(string Subject, int Requests, int FromPeople, int FromCompanies, int Articles);

/// <summary>Every frequent question, published or not, and what was asked the most in the last <paramref name="Days"/> days.</summary>
public sealed record HelpFaqDesk(IReadOnlyList<HelpArticleRow> Items, IReadOnlyList<HelpDemand> Demand, int Days);

/// <summary>
/// The frequent questions: the operation writes them, often out of what was asked, and they show in the help of every
/// company, each one to who it is for, before anything is asked again.
/// </summary>
public sealed class HelpFaqService(PlatformDbContext db, HelpRules rules, IMemoryCache cache, IAuditTrail audit, TimeProvider clock)
{
    public const int QuestionLength = 200;
    public const int AnswerLength = 4000;
    public const int Maximum = 300;
    private const int DemandDays = 90;
    private const string Key = "help-faq";

    /// <summary>Everyone reads the same questions: they are kept in memory for a moment, and forgotten when one changes here.</summary>
    private static readonly TimeSpan Kept = TimeSpan.FromSeconds(30);

    private sealed record Published(HelpArticle Article, HelpAudience Audience);

    public async Task<IReadOnlyList<HelpArticle>> ForAsync(HelpAudience audience, CancellationToken token)
    {
        var published = await cache.GetOrCreateAsync(Key, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = Kept;
            return (await db.HelpArticles.AsNoTracking().Where(item => item.Published).OrderBy(item => item.Position).ThenBy(item => item.CreatedAt).ToListAsync(token))
                .Select(item => new Published(new HelpArticle(item.Id, item.Question, item.Answer, item.Subject), item.Audience)).ToArray();
        });
        return (published ?? []).Where(item => item.Audience == HelpAudience.Everyone || item.Audience == audience).Select(item => item.Article).ToArray();
    }

    public async Task<Result<HelpFaqDesk>> DeskAsync(CancellationToken token)
    {
        var operation = rules.Operation();
        if (!operation.IsSuccess) return Result<HelpFaqDesk>.Failure(operation.Error);
        var items = await Ordered().AsNoTracking().ToListAsync(token);
        var since = clock.GetUtcNow() - TimeSpan.FromDays(DemandDays);
        var asked = await db.HelpRequests.AsNoTracking().Where(item => item.OpenedAt >= since)
            .GroupBy(item => new { item.Subject, item.ToOperation }).Select(group => new { group.Key.Subject, group.Key.ToOperation, Count = group.Count() }).ToListAsync(token);
        var demand = asked.GroupBy(item => item.Subject).Select(group => new HelpDemand(group.Key, group.Sum(item => item.Count),
                group.Where(item => !item.ToOperation).Sum(item => item.Count), group.Where(item => item.ToOperation).Sum(item => item.Count),
                items.Count(item => item.Published && item.Subject == group.Key)))
            .OrderByDescending(item => item.Requests).ThenBy(item => item.Subject, StringComparer.Ordinal).ToArray();
        return Result<HelpFaqDesk>.Success(new HelpFaqDesk(items.Select(Shown).ToArray(), demand, DemandDays));
    }

    public async Task<Result<HelpArticleRow>> SaveAsync(Guid? id, HelpArticleDraft draft, CancellationToken token)
    {
        var operation = rules.Operation();
        if (!operation.IsSuccess) return Result<HelpArticleRow>.Failure(operation.Error);
        var question = string.Join(' ', ChatTextGuard.Clean(draft.Question).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var answer = ChatTextGuard.Clean(draft.Answer);
        if (question.Length is 0 or > QuestionLength) return Invalid($"Escreva a pergunta, com até {QuestionLength} caracteres.");
        if (answer.Length is 0 or > AnswerLength) return Invalid($"Escreva a resposta, com até {AnswerLength} caracteres.");

        var now = clock.GetUtcNow();
        HelpArticleEntity? article;
        if (id is { } known)
        {
            article = await db.HelpArticles.SingleOrDefaultAsync(item => item.Id == known, token);
            if (article is null) return NotFound<HelpArticleRow>();
        }
        else
        {
            if (await db.HelpArticles.CountAsync(token) >= Maximum) return Invalid($"São até {Maximum} perguntas. Apague as que não servem mais.");
            article = new HelpArticleEntity { Id = Guid.NewGuid(), CreatedAt = now, Position = (await db.HelpArticles.MaxAsync(item => (int?)item.Position, token) ?? -1) + 1 };
            db.HelpArticles.Add(article);
        }

        article.Question = question;
        article.Answer = answer;
        article.Subject = HelpSubjects.OfAny(draft.Subject);
        article.Audience = draft.Audience switch { "participants" => HelpAudience.Participants, "administration" => HelpAudience.Administration, _ => HelpAudience.Everyone };
        article.Published = draft.Published;
        article.UpdatedAt = now;
        article.UpdatedBy = operation.Value;
        if (draft.SourceRequestId is { } source && await db.HelpRequests.SingleOrDefaultAsync(item => item.Id == source, token) is { } request) request.ArticleId = article.Id;
        await WriteAsync(operation.Value, "help.faq.saved", article.Id, token);
        await db.SaveChangesAsync(token);
        cache.Remove(Key);
        return Result<HelpArticleRow>.Success(Shown(article));
    }

    public async Task<Result<bool>> RemoveAsync(Guid id, CancellationToken token)
    {
        var operation = rules.Operation();
        if (!operation.IsSuccess) return Result<bool>.Failure(operation.Error);
        if (await db.HelpArticles.SingleOrDefaultAsync(item => item.Id == id, token) is not { } article) return NotFound<bool>();
        db.HelpArticles.Remove(article);
        await WriteAsync(operation.Value, "help.faq.removed", id, token);
        await db.SaveChangesAsync(token);
        cache.Remove(Key);
        return Result<bool>.Success(true);
    }

    /// <summary>The ones given come first, in this order; the others follow as they were.</summary>
    public async Task<Result<bool>> OrderAsync(IReadOnlyList<Guid>? ids, CancellationToken token)
    {
        var operation = rules.Operation();
        if (!operation.IsSuccess) return Result<bool>.Failure(operation.Error);
        var all = await Ordered().ToListAsync(token);
        var wanted = (ids ?? []).Distinct().Select(id => all.FirstOrDefault(item => item.Id == id)).OfType<HelpArticleEntity>().ToArray();
        var position = 0;
        foreach (var article in wanted.Concat(all.Except(wanted))) article.Position = position++;
        await db.SaveChangesAsync(token);
        cache.Remove(Key);
        return Result<bool>.Success(true);
    }

    private IQueryable<HelpArticleEntity> Ordered() => db.HelpArticles.OrderBy(item => item.Position).ThenBy(item => item.CreatedAt);

    private static HelpArticleRow Shown(HelpArticleEntity article) => new(article.Id, article.Question, article.Answer, article.Subject,
        article.Audience switch { HelpAudience.Participants => "participants", HelpAudience.Administration => "administration", _ => "everyone" }, article.Published, article.UpdatedAt);

    private Task WriteAsync(Guid by, string action, Guid article, CancellationToken token) =>
        audit.WriteAsync(new AuditRecord(by.ToString("D"), null, action, "help-article", article.ToString("D"), clock.GetUtcNow()), token);

    private static Result<HelpArticleRow> Invalid(string message) => HelpRules.Failure<HelpArticleRow>("help.faq.invalid", message);

    private static Result<T> NotFound<T>() where T : notnull => HelpRules.Failure<T>("help.not_found", "A pergunta não foi encontrada.");
}
