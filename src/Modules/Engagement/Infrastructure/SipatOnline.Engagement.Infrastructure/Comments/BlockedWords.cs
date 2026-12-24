using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using SipatOnline.Engagement.Application.Comments.Moderation;
using SipatOnline.Engagement.Domain.Text;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>The words the operation blocks. Every message is checked against them, so they stay in memory for a while.</summary>
public sealed class BlockedWords(PlatformDbContext db, IMemoryCache cache, IOptions<BlockedWordOptions> options) : IBlockedWords
{
    /// <summary>Where they are kept; whoever changes the list forgets them.</summary>
    public const string CacheKey = "blocked-words";

    public async Task<string?> FindAsync(string text, CancellationToken cancellationToken) => WordFilter.Find(text, await KeysAsync(cancellationToken));

    private async Task<IReadOnlyCollection<string>> KeysAsync(CancellationToken cancellationToken) =>
        (await cache.GetOrCreateAsync(CacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = options.Value.Kept;
            // by the word as it was typed: the phrases blocked before kept their key without the spaces
            return (await db.ChatBlockedWords.AsNoTracking().Select(item => item.Word).ToArrayAsync(cancellationToken)).Select(WordFilter.Key).ToArray();
        }))!;
}
