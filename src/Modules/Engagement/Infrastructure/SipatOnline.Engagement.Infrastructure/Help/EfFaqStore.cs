using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Application.Help.Faq;
using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Help;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>
/// The frequent questions in the database. The published ones are kept in memory for a moment, since everyone reads the
/// same ones, and forgotten whenever one changes here.
/// </summary>
public sealed class EfFaqStore(PlatformDbContext db, IMemoryCache cache, HelpOptions options, AfterCommit afterCommit) : IFaqStore
{
    private const string Key = "help-faq";

    public async Task<IReadOnlyList<FaqEntry>> PublishedAsync(CancellationToken cancellationToken) =>
        await cache.GetOrCreateAsync(Key, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = options.FaqKept;
            return await ReadAsync(db.HelpArticles.Where(item => item.Published), cancellationToken);
        }) ?? [];

    public Task<IReadOnlyList<FaqEntry>> AllAsync(CancellationToken cancellationToken) => ReadAsync(db.HelpArticles, cancellationToken);

    public async Task<FaqEntry?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.HelpArticles.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken) is { } row ? ToDomain(row) : null;

    public Task<int> CountAsync(CancellationToken cancellationToken) => db.HelpArticles.CountAsync(cancellationToken);

    public async Task<int> NextPositionAsync(CancellationToken cancellationToken) =>
        (await db.HelpArticles.MaxAsync(item => (int?)item.Position, cancellationToken) ?? -1) + 1;

    public async Task KeepAsync(FaqEntry entry, CancellationToken cancellationToken)
    {
        var row = await db.HelpArticles.SingleOrDefaultAsync(item => item.Id == entry.Id, cancellationToken);
        // the place of one already there is changed only by the order of them all
        if (row is null) db.HelpArticles.Add(row = new HelpArticleEntity { Id = entry.Id, CreatedAt = entry.CreatedAt, Position = entry.Position });
        (row.Question, row.Answer, row.Subject, row.Audience, row.Published) = (entry.Question, entry.Answer, entry.Subject, entry.Audience, entry.Published);
        (row.UpdatedAt, row.UpdatedBy) = (entry.UpdatedAt, entry.UpdatedBy);
        // written now, not with the rest of the step: the request it came out of points to it, by a foreign key, right after
        await db.SaveChangesAsync(cancellationToken);
        ReadAgain();
    }

    public async Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await db.HelpArticles.Where(item => item.Id == id).ExecuteDeleteAsync(cancellationToken) == 0) return false;
        ReadAgain();
        return true;
    }

    public async Task<bool> OrderAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken)
    {
        var wanted = ids.ToArray();
        var moved = await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE help."HelpArticles" AS article SET "Position" = asked.place - 1
            FROM unnest({wanted}) WITH ORDINALITY AS asked(id, place)
            WHERE article."Id" = asked.id AND article."Position" <> asked.place - 1
            """, cancellationToken);
        if (moved == 0) return false;
        ReadAgain();
        return true;
    }

    private static async Task<IReadOnlyList<FaqEntry>> ReadAsync(IQueryable<HelpArticleEntity> articles, CancellationToken cancellationToken) =>
        (await articles.AsNoTracking().OrderBy(item => item.Position).ThenBy(item => item.CreatedAt).ToListAsync(cancellationToken)).Select(ToDomain).ToArray();

    private void ReadAgain() => afterCommit.Run(() => cache.Remove(Key));

    private static FaqEntry ToDomain(HelpArticleEntity row) => FaqEntry.Kept(row.Id, row.Position, row.CreatedAt,
        new FaqContent(row.Question, row.Answer, row.Subject, row.Audience, row.Published), row.UpdatedBy, row.UpdatedAt);
}
