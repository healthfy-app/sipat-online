using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>What the chat keeps about each person: the notice they confirmed, where they read up to, whether they are silenced.</summary>
public interface IChatPresence
{
    Task<bool> AcceptedAsync(Guid user, CancellationToken cancellationToken);

    /// <summary>Keeps that the person confirmed the notice of this version. False when it already was, even at this very moment.</summary>
    Task<bool> AcceptAsync(ChatViewer viewer, DateTimeOffset now, CancellationToken cancellationToken);

    Task<bool> MutedAsync(Guid user, CancellationToken cancellationToken);

    /// <summary>Where the person read up to in a group: only forward.</summary>
    Task MarkAsync(ChatViewer viewer, ChatPlace place, long lastId, CancellationToken cancellationToken);
}
