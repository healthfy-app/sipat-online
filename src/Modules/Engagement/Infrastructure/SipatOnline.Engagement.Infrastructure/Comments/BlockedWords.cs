using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Domain.Text;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Chat;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>The words the operation blocks, as the chat keeps them in memory.</summary>
public sealed class BlockedWords(PlatformDbContext db, ChatPulse pulse) : IBlockedWords
{
    public async Task<string?> FindAsync(string text, CancellationToken cancellationToken) => WordFilter.Find(text, await pulse.WordsAsync(db, cancellationToken));
}
