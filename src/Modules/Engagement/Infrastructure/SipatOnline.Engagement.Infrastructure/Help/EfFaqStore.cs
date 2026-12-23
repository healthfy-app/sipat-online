using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Help;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>
/// The frequent questions in the database. The published ones are kept in memory for a moment, since everyone reads the
/// same ones, and forgotten whenever one is saved here.
/// </summary>
public sealed class EfFaqStore(PlatformDbContext db, IMemoryCache cache, HelpOptions options, AfterCommit afterCommit) : IFaqStore
{
    private const string Key = "help-faq";
    private readonly Dictionary<Guid, HelpArticleEntity> rows = [];

    public async Task<IReadOnlyList<FaqEntry>> PublishedAsync(CancellationToken cancellationToken) =>
        await cache.GetOrCreateAsync(Key, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = options.FaqKept;
            return (IReadOnlyList<FaqEntry>)(await Ordered().AsNoTracking().Where(item => item.Published).ToListAsync(cancellationToken)).Select(ToDomain).ToArray();
        }) ?? [];

    public async Task<IReadOnlyList<FaqEntry>> AllAsync(CancellationToken cancellationToken) =>
        (await Ordered().ToListAsync(cancellationToken)).Select(Held).ToArray();

    public async Task<FaqEntry?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.HelpArticles.SingleOrDefaultAsync(item => item.Id == id, cancellationToken) is { } row ? Held(row) : null;

    public Task<int> CountAsync(CancellationToken cancellationToken) => db.HelpArticles.CountAsync(cancellationToken);

    public async Task<int> NextPositionAsync(CancellationToken cancellationToken) =>
        (await db.HelpArticles.MaxAsync(item => (int?)item.Position, cancellationToken) ?? -1) + 1;

    public void Put(FaqEntry entry)
    {
        if (!rows.TryGetValue(entry.Id, out var row))
        {
            row = new HelpArticleEntity { Id = entry.Id, CreatedAt = entry.CreatedAt };
            db.HelpArticles.Add(row);
            rows[entry.Id] = row;
        }

        (row.Question, row.Answer, row.Subject, row.Audience, row.Position, row.Published) =
            (entry.Question, entry.Answer, entry.Subject, entry.Audience, entry.Position, entry.Published);
        (row.UpdatedAt, row.UpdatedBy) = (entry.UpdatedAt, entry.UpdatedBy);
    }

    public void Remove(FaqEntry entry)
    {
        if (rows.Remove(entry.Id, out var row)) db.HelpArticles.Remove(row);
    }

    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        await db.SaveChangesAsync(cancellationToken);
        afterCommit.Run(() => cache.Remove(Key));
    }

    private IQueryable<HelpArticleEntity> Ordered() => db.HelpArticles.OrderBy(item => item.Position).ThenBy(item => item.CreatedAt);

    private FaqEntry Held(HelpArticleEntity row)
    {
        rows[row.Id] = row;
        return ToDomain(row);
    }

    private static FaqEntry ToDomain(HelpArticleEntity row) => FaqEntry.Kept(row.Id, row.Question, row.Answer, row.Subject, row.Audience, row.Position, row.Published,
        row.CreatedAt, row.UpdatedAt, row.UpdatedBy);
}
