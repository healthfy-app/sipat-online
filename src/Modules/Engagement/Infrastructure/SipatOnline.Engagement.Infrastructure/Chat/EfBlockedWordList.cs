using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Application.Chat.Platform;
using SipatOnline.Engagement.Domain.Text;
using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Engagement.Infrastructure.Chat;

public sealed class EfBlockedWordList(PlatformDbContext db, IMemoryCache cache, AfterCommit afterCommit) : IBlockedWordList
{
    public async Task<IReadOnlyList<ChatBlockedWord>> ListAsync(CancellationToken cancellationToken) =>
        await db.ChatBlockedWords.AsNoTracking().OrderBy(item => item.Word).Select(item => new ChatBlockedWord(item.Id, item.Word)).ToListAsync(cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken) => db.ChatBlockedWords.CountAsync(cancellationToken);

    public async Task<IReadOnlyList<ChatBlockedWord>> AddAsync(
        IReadOnlyList<(string Word, string Key)> words, Guid by, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // a phrase blocked before may have its key without the spaces, which the index does not see as the same
        var blocked = (await db.ChatBlockedWords.AsNoTracking().Select(item => item.Word).ToArrayAsync(cancellationToken)).Select(WordFilter.Key).ToHashSet(StringComparer.Ordinal);
        words = words.Where(item => !blocked.Contains(item.Key)).ToArray();
        var asked = words.Select(item => new ChatBlockedWord(Guid.NewGuid(), item.Word)).ToArray();
        var ids = asked.Select(item => item.Id).ToArray();
        var texts = asked.Select(item => item.Word).ToArray();
        var keys = words.Select(item => item.Key).ToArray();
        var entered = await db.Database.SqlQuery<Guid>($"""
            INSERT INTO chat."BlockedWords" ("Id", "Word", "WordKey", "CreatedAt", "CreatedBy")
            SELECT item.id, item.word, item.key, {now}, {by}
            FROM unnest({ids}, {texts}, {keys}) AS item(id, word, key)
            ON CONFLICT ("WordKey") DO NOTHING
            RETURNING "Id" AS "Value"
            """).ToListAsync(cancellationToken);
        if (entered.Count > 0) ReadAgain();
        return asked.Where(item => entered.Contains(item.Id)).ToArray();
    }

    public async Task<bool> RemoveAsync(Guid wordId, CancellationToken cancellationToken)
    {
        if (await db.ChatBlockedWords.Where(item => item.Id == wordId).ExecuteDeleteAsync(cancellationToken) == 0) return false;
        ReadAgain();
        return true;
    }

    private void ReadAgain() => afterCommit.Run(() => cache.Remove(BlockedWords.CacheKey));
}
