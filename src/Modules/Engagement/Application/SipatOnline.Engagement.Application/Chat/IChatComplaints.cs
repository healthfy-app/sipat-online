using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>What was reported about the messages. It remembers nothing between one call and the next.</summary>
public interface IChatComplaints
{
    Task<ChatComplaint?> FindAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Keeps a report. False when this person had already reported the message, even at this very moment.</summary>
    Task<bool> TryAddAsync(ChatComplaint complaint, CancellationToken cancellationToken);

    /// <summary>The moderation already decided on a report of this message.</summary>
    Task<bool> ReviewedAsync(long messageId, CancellationToken cancellationToken);

    /// <summary>Another report of the message still waits.</summary>
    Task<bool> OthersWaitAsync(long messageId, Guid except, CancellationToken cancellationToken);

    /// <summary>Keeps who decided on it and when. False when someone else had already decided.</summary>
    Task<bool> SettleAsync(ChatComplaint complaint, CancellationToken cancellationToken);

    /// <summary>Everything that waits about the message is over.</summary>
    Task SettleAllAsync(long messageId, Guid by, DateTimeOffset now, CancellationToken cancellationToken);
}
