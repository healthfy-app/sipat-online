using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>
/// The messages of the chat. It remembers nothing between one call and the next: a message is changed while it is held
/// (<see cref="HoldAsync"/>), inside the transaction that keeps the change.
/// </summary>
public interface IChatPosts
{
    /// <summary>The message, which nobody else changes until the transaction ends: two people deciding on it at once go one after the other.</summary>
    Task<ChatPost?> HoldAsync(long id, CancellationToken cancellationToken);

    /// <summary>The message is one this viewer moderates.</summary>
    Task<bool> ModeratedAsync(ChatViewer viewer, long id, CancellationToken cancellationToken);

    /// <summary>Keeps a new message and numbers it. Its author read the group up to it: both are kept together.</summary>
    Task AddAsync(ChatPost post, ChatPlace place, CancellationToken cancellationToken);

    /// <summary>Keeps what changed of a message held.</summary>
    Task UpdateAsync(ChatPost post, CancellationToken cancellationToken);
}
