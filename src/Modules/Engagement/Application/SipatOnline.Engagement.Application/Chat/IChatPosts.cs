using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>The messages of the chat. Each one found or added keeps its row, which <see cref="Put"/> brings up to date.</summary>
public interface IChatPosts
{
    Task<ChatPost?> FindAsync(long id, CancellationToken cancellationToken);

    /// <summary>The message is one this viewer moderates.</summary>
    Task<bool> ModeratedAsync(ChatViewer viewer, long id, CancellationToken cancellationToken);

    /// <summary>Keeps a new message, and numbers it.</summary>
    Task AddAsync(ChatPost post, CancellationToken cancellationToken);

    void Put(ChatPost post);

    Task SaveAsync(CancellationToken cancellationToken);
}
