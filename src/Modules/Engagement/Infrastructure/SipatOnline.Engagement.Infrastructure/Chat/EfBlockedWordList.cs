using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Application.Chat.Platform;
using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Chat;

namespace SipatOnline.Engagement.Infrastructure.Chat;

public sealed class EfBlockedWordList(PlatformDbContext db, IMemoryCache cache, AfterCommit afterCommit) : IBlockedWordList
{
    public async Task<IReadOnlyList<ChatBlockedWord>> ListAsync(CancellationToken cancellationToken) =>
        await db.ChatBlockedWords.AsNoTracking().OrderBy(item => item.Word).Select(item => new ChatBlockedWord(item.Id, item.Word)).ToListAsync(cancellationToken);

    public async Task<IReadOnlySet<string>> KeysAsync(CancellationToken cancellationToken) =>
        (await db.ChatBlockedWords.AsNoTracking().Select(item => item.WordKey).ToListAsync(cancellationToken)).ToHashSet();

    public ChatBlockedWord Add(string word, string key, Guid by, DateTimeOffset now)
    {
        var row = new ChatBlockedWordEntity { Id = Guid.NewGuid(), Word = word, WordKey = key, CreatedAt = now, CreatedBy = by };
        db.ChatBlockedWords.Add(row);
        return new ChatBlockedWord(row.Id, row.Word);
    }

    public async Task<bool> RemoveAsync(Guid wordId, CancellationToken cancellationToken)
    {
        var word = await db.ChatBlockedWords.SingleOrDefaultAsync(item => item.Id == wordId, cancellationToken);
        if (word is null) return false;
        db.ChatBlockedWords.Remove(word);
        return true;
    }

    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        await db.SaveChangesAsync(cancellationToken);
        afterCommit.Run(() => cache.Remove(BlockedWords.CacheKey));
    }
}
